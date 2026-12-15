using DnD.Model;
using System.Collections.Generic;
using UnityEngine;

namespace DnD.UI
{
    public class SkillsRow : MonoBehaviour
    {
        [SerializeField]
        private List<SkillItem> items;

        public void SetItem(int index, SkillDefinition skill, CharacterData character)
        {
            items[index].Invalidate(skill, character);
        }

        public void SetEditable(bool value)
        {
            for(var i=0;i<items.Count;i++)
            {
                items[i].SetEditable(value);
            }
        }
    }
}