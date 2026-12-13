namespace Game.Code.Configuration.Runtime.Ability
{
    using System.Collections.Generic;
    using Description;
    using UniGame.Ecs.Proto.Tags.Data;
    using UnityEngine;

#if ODIN_INSPECTOR
    using Sirenix.OdinInspector;
#endif
    
#if UNITY_EDITOR
    using UniModules.Editor;
#endif

    [CreateAssetMenu(fileName = "Ability Configuration", menuName = "Game/Ability/Ability Configuration")]
    public sealed class AbilityConfiguration : ScriptableObject
    {
        // Что это за способность. По этим тегам её находят тактика и модификаторы, номер слота им не нужен
        [TagIdMask]
        public TagId abilityTags;

        // С любым из этих тегов владелец способность не начинает. Уже начатую не прерывает
        [TagIdMask]
        public TagId activationBlockedTags;

#if ODIN_INSPECTOR
        [PropertySpace(8)]
#endif
        [SerializeReference]
        public List<IAbilityBehaviour> abilityBehaviours = new List<IAbilityBehaviour>();
        
#if ODIN_INSPECTOR
        [Button]
#endif
        public void Save()
        {
#if UNITY_EDITOR
            this.SaveAsset();
#endif
        }
    }
}