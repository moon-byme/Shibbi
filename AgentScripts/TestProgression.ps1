$ErrorActionPreference = 'Stop'
# Compile the actual standalone model and definition without Unity components.
$catalog = Get-Content "$PSScriptRoot/../Assets/Activities/ActivityCatalog.cs" -Raw
$model = Get-Content "$PSScriptRoot/../Assets/Activities/ProgressionController.cs" -Raw
$definition = $catalog.Substring($catalog.IndexOf('[Serializable]'), $catalog.IndexOf('[CreateAssetMenu') - $catalog.IndexOf('[Serializable]'))
$body = $model.Substring($model.IndexOf('public readonly struct RewardGrant'), $model.IndexOf('[DisallowMultipleComponent]') - $model.IndexOf('public readonly struct RewardGrant'))
Add-Type -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Linq;
$definition
$body
public static class ProgressionCheck {
    public static int Runs;
    public static void Visit(string[] ids, int index) {
        if (index < ids.Length) {
            for (int i=index; i<ids.Length; i++) {
                var copy=(string[])ids.Clone();
                copy[index]=ids[i];
                copy[i]=ids[index];
                Visit(copy,index+1);
            }
            return;
        }
        var definitions=ids.Select(id=>new ActivityDefinition{id=id, implemented=true}).ToArray();
        var model=new ProgressionModel(definitions);
        for(int i=0; i<5; i++) {
            string id=ids[i];
            RewardGrant grant;
            if(!model.TryComplete(id,id,out grant) || grant.Amount!=5 ||
               model.TryComplete(id,id,out grant) || model.Total!=5*(i+1) ||
               model.Level!=(i==4?1:0)) throw new Exception("First or duplicate: "+id);
        }
        foreach(var id in ids) {
            RewardGrant grant;
            if(!model.TryComplete(id,id+"-repeat",out grant) || grant.Amount!=1 ||
               model.Level!=1) throw new Exception("Repeat: "+id);
        }
        if(model.Total!=30) throw new Exception("Balance capped");
        definitions[4].implemented=false;
        var locked=new ProgressionModel(definitions);
        for(int i=0;i<30;i++) {
            RewardGrant grant;
            if(!locked.TryComplete(ids[i%4],i.ToString(),out grant) || locked.Level!=0 ||
                locked.TryComplete(ids[4],"blocked",out grant)) throw new Exception("Premature unlock");
        }
        Runs++;
    }
}
"@
[ProgressionCheck]::Visit(@('rest','give-paw','affection','play','music'),0)
if ([ProgressionCheck]::Runs -ne 120) { throw 'Incomplete permutation coverage' }
Write-Output 'PASS 120 activity orders including repeats, duplicates and unavailable activities'
