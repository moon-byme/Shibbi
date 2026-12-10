using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Petble.Interaction;
namespace Petble.Activities
{
    public readonly struct RewardGrant
    {
        public readonly string CompletionId,ActivityId;
        public readonly int Amount,Total,Level;
        public RewardGrant(string completion,string activity,int amount,int total,int level)
        { CompletionId=completion;ActivityId=activity;Amount=amount;Total=total;Level=level; }
    }
    // Session-only recreational progress. No participant data or clinical inference.
    public sealed class ProgressionModel
    {
        readonly Dictionary<string,ActivityDefinition> definitions=new Dictionary<string,ActivityDefinition>();
        readonly HashSet<string> completed=new HashSet<string>(),receipts=new HashSet<string>();
        public int Total {get;private set;}
        public int Level {get;private set;}
        public bool AccessoryUnlocked => Level>=1;
        public int CompletedActivities => completed.Count;
        public bool IsCompleted(string activity) => completed.Contains(activity);
        public ProgressionModel(IEnumerable<ActivityDefinition> catalog)
        {
            foreach(var item in catalog??Array.Empty<ActivityDefinition>())
                if(item!=null&&!string.IsNullOrWhiteSpace(item.id)&&!definitions.ContainsKey(item.id))
                    definitions.Add(item.id,new ActivityDefinition{id=item.id,mandatory=item.mandatory,implemented=item.implemented});
        }
        public bool TryComplete(string activity,string receipt,out RewardGrant grant)
        {
            grant=default;
            if(string.IsNullOrWhiteSpace(receipt)||string.IsNullOrWhiteSpace(activity)||
                !definitions.TryGetValue(activity,out var definition)||!definition.implemented||receipts.Contains(receipt))return false;
            receipts.Add(receipt);
            int amount=completed.Add(activity)?6:2;Total+=amount;
            var required=definitions.Values.Where(d=>d.mandatory&&d.implemented).ToArray();
            if(Total>=ProgressionController.Goal&&required.Length==3&&required.All(d=>completed.Contains(d.id)))Level=1;
            grant=new RewardGrant(receipt,activity,amount,Total,Level);return true;
        }
    }
    [DisallowMultipleComponent]
    public sealed class ProgressionController : MonoBehaviour
    {
        [SerializeField] private ActivityCatalog catalog;
        public const int Goal=25;
        public const string AccessoryId="level1-accessory";
        public ProgressionModel Model {get;private set;}
        public event Action<RewardGrant> Awarded;
        public event Action Reset;
        public event Action<string> AccessoryUnlocked;
        private int sessionVersion=-1;
        private void Awake()=>EnsureSession();
        private void OnEnable()=>EnsureSession();
        private void EnsureSession() { if(Model==null||sessionVersion!=InteractionSession.Version)ResetSession(); }
        public void Configure(ActivityCatalog value) { catalog=value; }
        public bool Complete(string activity,string receipt)
        {
            EnsureSession();
            int oldLevel=Model.Level;
            if(!Model.TryComplete(activity,receipt,out var grant))return false;
            Awarded?.Invoke(grant);
            if(oldLevel==0&&Model.Level==1)AccessoryUnlocked?.Invoke(AccessoryId);
            return true;
        }
        [ContextMenu("Technical tests/Reset session progress")]
        public void ResetSession() { sessionVersion=InteractionSession.Version;Model=new ProgressionModel(catalog!=null?catalog.activities:null);Reset?.Invoke(); }
    }
}
