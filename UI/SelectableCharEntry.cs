using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;

namespace MemorialScreen.UI
{
    /// <summary>
    /// Behavior for the selectable character entries in the memorial menu list.
    /// Makes sure that the elements are interactable and selectable.
    /// Also helps initialize the elements.
    /// </summary>
    public class SelectableCharEntry : Selectable
    {
        public MemorialMenu myMenu;
        public string characterID;

        protected override void Awake()
        {
            base.Awake();
            Navigation myNav = navigation;
            myNav.mode = Navigation.Mode.Automatic;

            SetupColorBlock();
        }

        private void SetupColorBlock()
        {
            ColorBlock myblock = colors;
            myblock.highlightedColor = new Color32(153, 153, 153, 255);
            myblock.normalColor = new Color32(60, 60, 60, 255);
            myblock.pressedColor = new Color32(230, 230, 230, 255);
            myblock.selectedColor = new Color32(177, 204, 163, 255);
            colors = myblock;
        }

        /// <summary>
        /// Initialize this entry with the owning menu, character id and the actual memorial entry.
        /// </summary>
        /// <param name="owner"></param>
        /// <param name="cId"></param>
        /// <param name="cEntry"></param>
        public void SetCharEntry(MemorialMenu owner, string cId, MemorialEntry cEntry)
        {
            myMenu = owner;
            characterID = cId;

            //Set the status image that indicates what type of ending the run had
            Transform goImg = gameObject.transform.Find(MemorialMenu.ListTemplateImgName);
            Image myImage = goImg.gameObject.GetComponent<Image>();
            string spriteName = null;
            switch (cEntry.runEndType)
            {
                case MemorialEntry.eRunEndType.Biopod:
                    spriteName = "Moodles/cargo";
                    //spriteName = "Sprite/blueheart";
                    break;
                case MemorialEntry.eRunEndType.Escape:
                    spriteName = "Moodles/happy";
                    break;
                case MemorialEntry.eRunEndType.Merc:
                    //spriteName = "Sprite/mercscarf.asset";
                    spriteName = "Moodles/confused"; //Can't get the sprite to load properly rn
                    break;
                default:
                    spriteName = "Moodles/death";
                    break;
            }
            myImage.sprite = Resources.Load<Sprite>(spriteName);
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            //Deselect effectively triggers on focus lost.
            //So, clicking on any other interactive controls calls Deselect and we want to keep our entry selected while using the inputboxes in the char info.
            //So do nothing here.
        }

        public override void OnSelect(BaseEventData eventData)
        {
            base.OnSelect(eventData);
            myMenu.SelectChar(this);
        }
    }
}
