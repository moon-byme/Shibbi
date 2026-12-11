using System;
using UnityEngine;
namespace Petble.Activities
{
    [Serializable] public sealed class ActivityDefinition
    {
        public string id;
        public bool mandatory=true,implemented;
    }
    [CreateAssetMenu(menuName="Petble/Activity catalog")]
    public sealed class ActivityCatalog : ScriptableObject
    {
        public ActivityDefinition[] activities={
            new ActivityDefinition{id="rest",implemented=true},
            new ActivityDefinition{id="affection",implemented=true},
            new ActivityDefinition{id="give-paw",implemented=true}};
    }
}
