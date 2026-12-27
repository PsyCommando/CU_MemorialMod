using CUCoreLib.ContentReload;
using CUCoreLib.Data;
using CUCoreLib.Helpers;
using CUCoreLib.Registries;
using CUCoreLib.Saving;
using MemorialScreen.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Device;
using UnityEngine.EventSystems;
using UnityEngine.IO;
using UnityEngine.SceneManagement;
using UnityEngine.SocialPlatforms;
using UnityEngine.TextCore.Text;
using UnityEngine.UI;


namespace MemorialScreen
{
    /// <summary>
    /// A CUCoreLib UI to display the previous ended run as a memorial kind of thing...
    /// </summary>
    public sealed class MemorialMenu
    {
        /// <summary>
        /// Internal Lazy object for the singleton instance.
        /// </summary>
        static private System.Lazy<MemorialMenu> _instance = new(() => new MemorialMenu());

        /// <summary>
        /// Public facing singleton instance of the menu.
        /// </summary>
        static public MemorialMenu Instance => _instance.Value;

        private CUCoreUIScreen screen;

        public bool IsOpen => screen != null && screen.IsOpen;

        /// <summary>
        /// Currently selected entry in the list view.
        /// </summary>
        private MemorialEntry SelectedEntry = null;

        /// <summary>
        /// Specimen ID of the selected memorial entry before the memorial file was last reloaded.
        /// Used to prevent losing our current entry when changing something like the nickname of a character.
        /// </summary>
        private string selectedCharIdBeforeReload = null;

        /// <summary>
        /// Dictionary storing all ended runs data by their saw subject IDs as key (example : "#12345").
        /// </summary>
        private Dictionary<string, MemorialEntry> MemorialEntries = new Dictionary<string, MemorialEntry>();

        static private readonly string ListTemplateName = "rowCharListEntry";
        static public readonly string ListTemplateImgName = "imgCharListEntry";
        private static readonly string ListTemplateTextName = "textCharListEntry";

        static private readonly Color32 colorGood = new Color32{ r = 43, g = 102, b = 31, a = 255 };
        static private readonly Color32 colorBad = new Color32 { r = 150, g = 0, b = 0, a = 255 };
        static private readonly Color32 colorNeutral = new Color32 { r = 102, g = 87, b = 87, a = 255 };
        static private readonly Color32 colorYetHopeful = new Color32 { r = 141, g = 198, b = 217, a = 255 };
        static private readonly Color32 colorHollow = new Color32 { r = 64, g = 48, b = 48, a = 255 };

        static private readonly float MinVisibleSaturation = 20.0f;
        static private readonly float MinVisibleValue = 40.0f;


        public void Open()
        {
            if (IsOpen) 
                return;

            string embededUI = CUCoreUI.LoadEmbedded("UI/MemorialMenu.cclui.json");
            screen = CUCoreUI.Open(embededUI, this);

            //Initially show an empty list and an empty character info screen
            PanelCharInfo.enabled = false;
            UpdateMemorialFromSaved();

            MenuParallax.instance.enabled = false;
            MemorialButtonOverlay.Instance.Close();
        }

        public void Close()
        {
            ClearReport();
            SelectedEntry = null;
            selectedCharIdBeforeReload = null;
            ClearListRows();
            MemorialEntries.Clear();
            screen?.Close();

            MenuParallax.instance.enabled = true;
            MemorialButtonOverlay.Instance.Open();
        }

        /// <summary>
        /// Reload the memorial data from file, save the currently selected entry to restore it after.
        /// </summary>
        private void UpdateMemorialFromSaved()
        {
            //Keep the current ID saved
            if (SelectedEntry != null)
                selectedCharIdBeforeReload = SelectedEntry.subjectId.ToString();
            else
                selectedCharIdBeforeReload = null;

            //Clean up, and hide the info panel
            SelectedEntry = null;
            ClearReport();
            screen.ClearSpawned(ListTemplateName);
            MemorialEntries.Clear();
            PanelCharInfo.enabled = false;

            //Actually load the file
            try
            {
                if (!MemorialUtilities.HasMemorialData())
                    return;
                LoadMemorialData();
            }
            catch (System.Exception ex)
            {
                Debug.Log("Error while parsing memorial data. " + ex);
                return;
            }
            PanelCharInfo.enabled = true;

            //Try to re-select the previously selected character
            if(selectedCharIdBeforeReload != null && MemorialEntries.ContainsKey(selectedCharIdBeforeReload))
                SelectChar(selectedCharIdBeforeReload);
        }

        /// <summary>
        /// Delete the specified character ID from the memorial data.
        /// </summary>
        /// <param name="charID"></param>
        /// <exception cref="Exception"></exception>
        private void DeleteMemorialEntry(int charID)
        {
            if (SelectedEntry.subjectId == charID)
                SelectedEntry = null; //Make sure we don't try to access a dead ref after reloading

            ConsoleScript.instance.LogToConsole($"Deleting character #{charID}'s memorial entry and screenshot!");
            Debug.Log($"Deleting character #{charID}'s memorial entry and screenshot!");
            if (!MemorialEntries.Remove(charID.ToString()))
                throw new System.Exception($"Character ID {charID} not found!");

            MemorialUtilities.DeleteCharScreenshot(charID);

            SaveMemorialData();
            UpdateMemorialFromSaved();
        }

        /// <summary>
        /// Loads the memorial data file into the list view and into the dictionary.
        /// </summary>
        private void LoadMemorialData()
        {
            MemorialUtilities.LoadMemorialData(out MemorialEntries);

            foreach(var entry in MemorialEntries)
            {
                string entryId = entry.Value.subjectId.ToString();
                string entryText = $"#{entryId}";
                string nickname = entry.Value.subjectNickname;
                if (!string.IsNullOrWhiteSpace(nickname))
                    entryText = $"\"{nickname}\"";
                entryText += " - " + entry.Value.subjectPhysicalStatus;

                //Keep a sorted list of them too.
                AddListRow($"{MemorialUtilities.GetSawIDFromSpeciesName(MemorialEntries[entryId].subjectSpecies)} - {entryText}", MemorialEntries[entryId]);
            }
        }

        private void SaveMemorialData()
        {
            MemorialUtilities.SaveMemorialData(MemorialEntries);
        }


        private Image MemorialMainPanel => screen.Get<Image>("MemorialMainPanel");
        private ScrollRect ListMemorialChars => screen.Get<ScrollRect>("listMemorialChars");
        private RectTransform GrpButtons => screen.Get<RectTransform>("grpButtons");
        private Button ButtonCloseMemorial => screen.Get<Button>("buttonCloseMemorial");
        private Button ButtonDeleteMemorialEntry => screen.Get<Button>("buttonDeleteMemorialEntry");
        private Image PanelCharInfo => screen.Get<Image>("panelCharInfo");
        private TextMeshProUGUI TextCharName => screen.Get<TextMeshProUGUI>("textCharName");
        private ScrollRect ScrollCharInfo => screen.Get<ScrollRect>("scrollCharInfo");
        private TMP_InputField InputCharNickname => screen.Get<TMP_InputField>("inputCharNickname");
        private TextMeshProUGUI TextCharSpecies => screen.Get<TextMeshProUGUI>("textCharSpecies");
        private TextMeshProUGUI TextCharAge => screen.Get<TextMeshProUGUI>("textCharAge");
        private TextMeshProUGUI TextCharPhysicalStatus => screen.Get<TextMeshProUGUI>("textCharPhysicalStatus");
        private TextMeshProUGUI TextCharMentalStatus => screen.Get<TextMeshProUGUI>("textCharMentalStatus");
        private Image ImageLastLoc => screen.Get<Image>("imageLastLoc");
        private TextMeshProUGUI TextLastLocation => screen.Get<TextMeshProUGUI>("textLastLocation");
        private TextMeshProUGUI TextMsnCargoStatus => screen.Get<TextMeshProUGUI>("textMsnCargoStatus");
        private TextMeshProUGUI TextCharReportDate => screen.Get<TextMeshProUGUI>("textCharReportDate");
        private TextMeshProUGUI TextCharMsnTime => screen.Get<TextMeshProUGUI>("textCharMsnTime");
        private TextMeshProUGUI TextCharMsnDepth => screen.Get<TextMeshProUGUI>("textCharMsnDepth");
        private TextMeshProUGUI TextCharCalories => screen.Get<TextMeshProUGUI>("textCharCalories");
        private RectTransform GrpLastHealthHudIcons => screen.Get<RectTransform>("grpLastHealthHudIcons");
        private Image ImgCharLastVisual => screen.Get<Image>("imgCharLastVisual");
        private TextMeshProUGUI TextCharWeight => screen.Get<TextMeshProUGUI>("textCharWeight");
        private TextMeshProUGUI TextCharHeight => screen.Get<TextMeshProUGUI>("textCharHeight");
        private TextMeshProUGUI TextCharStats => screen.Get<TextMeshProUGUI>("textCharStats");
        private TextMeshProUGUI TextCharChip => screen.Get<TextMeshProUGUI>("textCharChip");


        private CUCoreUIItem AddListRow(string rowText, MemorialEntry rowEntry)
        {
            var item = screen.Spawn(ListTemplateName);
            item.Root.name = $"Row{rowEntry.subjectId}";
            //item.SetText(ListTemplateName, rowText);

            Transform myTextTransform = item.Root.transform.Find(ListTemplateTextName);
            TextMeshProUGUI myText = myTextTransform.gameObject.GetComponent<TextMeshProUGUI>();
            myText.text = rowText;
            myText.raycastTarget = false;

            SelectableCharEntry myNewRow = item.Root.AddComponent<SelectableCharEntry>();
            myNewRow.interactable = true;
            myNewRow.SetCharEntry(this, rowEntry.subjectId.ToString(), rowEntry);
            return item;
        }

        private void ClearListRows()
        {
            screen.ClearSpawned(ListTemplateName);
        }

        private void FillReport(MemorialEntry entry)
        {
            string charNameStr = $"#{entry.subjectId}";
            if (!string.IsNullOrEmpty(entry.subjectNickname))
            {
                charNameStr = $"{charNameStr} \"{entry.subjectNickname}\"";
                InputCharNickname.SetTextWithoutNotify(entry.subjectNickname);
            }
            else
                InputCharNickname.SetTextWithoutNotify(string.Empty);

            InputCharNickname.interactable = true;
            InputCharNickname.readOnly = false;
            InputCharNickname.caretColor = Color.white;
            InputCharNickname.contentType = TMP_InputField.ContentType.Name;
            InputCharNickname.inputType = TMP_InputField.InputType.Standard;

            charNameStr = $"{MemorialUtilities.GetSawIDFromSpeciesName(entry.subjectSpecies)}-{charNameStr}";
            TextCharName.SetText(charNameStr);
            TextCharSpecies.SetText(MemorialUtilities.GetSpeciesDisplayNameFromSpeciesName(entry.subjectSpecies));
            TextCharAge.SetText($"{entry.subjectAge} years old");
            TextCharWeight.SetText($"{entry.subjectWeight} kg");
            TextCharHeight.SetText($"{entry.subjectHeight} cm");
            TextCharStats.SetText($"STR: {entry.subjectStrength}, RES: {entry.subjectResilience}, INT: {entry.subjectIntelligence}");
            TextCharChip.SetText(entry.subjectChipped? "ONLINE" : "ERROR");
            TextCharChip.faceColor = entry.subjectChipped? colorGood : colorBad;    

            TextLastLocation.SetText(MemorialUtilities.GetLayerName(entry.subjectLastLocationId));
            ImageLastLoc.sprite = MemorialUtilities.GetImageForLayer(entry.subjectLastLocationId);

            //Mission report stats
            TextCharReportDate.SetText(entry.cargoMissionReportDate);
            TextMsnCargoStatus.SetText(entry.cargoMissionStatus);
            TextMsnCargoStatus.faceColor = GetCargoMissionStatusTextColor(entry);

            TextCharPhysicalStatus.SetText(entry.subjectPhysicalStatus);
            TextCharPhysicalStatus.faceColor = GetCharPhysicalStatusTextColor(entry);

            FillCharMentalHealth(entry);

            TextCharMsnTime.SetText(entry.cargoMissionTime);
            TextCharMsnDepth.SetText(entry.cargoMissionDepth);
            TextCharCalories.SetText($"{entry.cargoMissionCalories} cal");

            //Load the saved png for the character if it exists, otherwise blank image
            ImgCharLastVisual.sprite = MemorialUtilities.GetCharacterPic(entry.subjectId);
            SetEnabledCharInfoFields(true);
        }

        private Color32 GetCargoMissionStatusTextColor(MemorialEntry entry)
        {
            switch(entry.runEndType)
            {
                case MemorialEntry.eRunEndType.Biopod:
                    return colorGood;
                case MemorialEntry.eRunEndType.Escape:
                    return colorNeutral;
                case MemorialEntry.eRunEndType.Merc:
                    return colorBad;
                default:
                    return colorNeutral;
            }
        }

        private Color32 GetCharPhysicalStatusTextColor(MemorialEntry entry)
        {
            switch(entry.runEndType)
            {
                case MemorialEntry.eRunEndType.Biopod:
                    return colorGood;
                case MemorialEntry.eRunEndType.Deceased:
                    return colorBad;
                default:
                    return colorNeutral;
            }
        }

        private Color32 GetCharMentalStatusTextColor(MemorialEntry entry)
        {
            Color32 myColor = new Color32();
            if (entry.subjectIsHollow)
                myColor = colorHollow;
            else if (entry.subjectHadLastStand)
                myColor = colorYetHopeful;
            else
            {
                float hue = 0.0f;
                float sat = 0.0f;
                float val = 90.0f;
                float moodMult = (((float)System.Math.Abs((int)entry.subjectLastMoodIndex)) / 10.0f);
                if ((int)entry.subjectLastMoodIndex < 0)
                {
                    
                    hue = 360.0f - (moodMult * 10.0f); //Add a slight hue shift; //358
                    sat = (moodMult * 50.0f) + MinVisibleSaturation; //30
                    val = (moodMult * 50.0f) + MinVisibleValue; //50
                }
                else
                {
                    hue = 100.0f + (moodMult * 10.0f); //Add a slight hue shift
                    sat = (moodMult * 80.0f) + MinVisibleSaturation;
                    val = 60.0f - (moodMult * 20.0f);
                }

                //Unity isn't following standards so turn them into a set of 0.0 to 1.0 values
                myColor = Color.HSVToRGB(hue/360f, sat/100f, val/100f); 
                myColor.a = 255;
            }
            return myColor;
        }

        private void FillCharMentalHealth(MemorialEntry entry)
        {
            TextCharMentalStatus.SetText(entry.subjectMentalStatus);
            TextCharMentalStatus.faceColor = GetCharMentalStatusTextColor(entry);
            TextCharMentalStatus.characterSpacing = 0;
            TextCharMentalStatus.outlineColor = new Color32(0, 0, 0, 0);

            if (entry.subjectIsHollow)
            {
                TextCharMentalStatus.characterSpacing = 3;
                TextCharMentalStatus.fontWeight = FontWeight.Heavy;
                TextCharMentalStatus.outlineColor = new Color32(56, 0, 0, 255);
            }
            else if (entry.subjectHadLastStand)
            {
                TextCharMentalStatus.fontWeight = FontWeight.Light;
            }
            else if ((int)entry.subjectLastMoodIndex < 0)
            {
                if ((int)entry.subjectLastMoodIndex < -8)
                {
                    TextCharMentalStatus.characterSpacing = 2;
                }
                TextCharMentalStatus.fontWeight = FontWeight.SemiBold;
            }
            else
            {
                TextCharMentalStatus.fontWeight = FontWeight.Regular;
            }
        }

        private void ClearReport()
        {
            InputCharNickname.SetTextWithoutNotify(string.Empty);
            TextCharName.SetText(string.Empty);
            TextCharSpecies.SetText(string.Empty);
            TextCharAge.SetText(string.Empty);
            TextCharWeight.SetText(string.Empty);
            TextCharHeight.SetText(string.Empty);
            TextCharStats.SetText(string.Empty);
            TextCharChip.SetText(string.Empty);

            TextLastLocation.SetText(string.Empty);
            ImageLastLoc.sprite = null;

            TextCharReportDate.SetText(string.Empty);
            TextMsnCargoStatus.SetText(string.Empty);
            TextCharPhysicalStatus.SetText(string.Empty);
            TextCharMentalStatus.SetText(string.Empty);
            TextCharMsnTime.SetText(string.Empty);
            TextCharMsnDepth.SetText(string.Empty);
            TextCharCalories.SetText(string.Empty);

            ImgCharLastVisual.sprite = null;

            SetEnabledCharInfoFields(false);
        }

        /// <summary>
        /// Hides or unhides the fields under the CharInfo panel.
        /// </summary>
        /// <param name="enable">true to show the fields, false to hide them.</param>
        private void SetEnabledCharInfoFields(bool enable)
        {
            foreach (var comp in ScrollCharInfo.GetComponentsInChildren<RectTransform>(true))
            {
                comp.gameObject.SetActive(enable);
            }
        }

        // buttonClose
        private void OnButtonCloseClicked()
        {
            //Hide the memorial
            Close();
        }

        private void OnButtonDeleteClicked()
        {
            if (SelectedEntry == null)
                return;

            CUCoreLib.Helpers.CUCoreUtils.StartCoroutine(
                QuestionDialog.DisplayQuestionDialog(
                    $"Really delete forever #{SelectedEntry.subjectId}-{SelectedEntry.subjectNickname}?", 
                    MemorialMainPanel.gameObject.transform.parent.gameObject,
                    () => { DeleteMemorialEntry(SelectedEntry.subjectId); },
                    () => { }
                    ));

            ConsoleScript.instance.LogToConsole("Dialog dialog display complete!");
            Debug.Log("Dialog dialog display complete!");
        }

        // inputCharNickname
        private void OnInputChangedCharNickname(string text)
        {
            //TODO: Is this needed?
        }

        // inputCharNickname
        private void OnInputSubmitCharNickname(string text)
        {
            //Character nickname changed
            ConsoleScript.instance.LogToConsole($"Character {SelectedEntry.subjectId} nickname changing to {text}");

            MemorialEntries[SelectedEntry.subjectId.ToString()].subjectNickname = text;

            //Save and reload the memorial data
            SaveMemorialData();
            UpdateMemorialFromSaved();
        }

        public void SelectChar(SelectableCharEntry chEntry)
        {
            SelectChar(chEntry.characterID);
        }

        public void SelectChar(string characterId)
        {
            //Don't bother if we're already selected
            if (MemorialEntries[characterId] == SelectedEntry)
                return;
            SelectedEntry = MemorialEntries[characterId];
            ClearReport();
            FillReport(SelectedEntry);
        }

        //public void DeselectChar(SelectableCharEntry chEntry)
        //{
        //    //We don't really care about deselect event, keep the last thing selected.

        //    //ConsoleScript.instance.LogToConsole($"Deselected character {chEntry?.name}");
        //    ////Don't bother if we're not even really selected
        //    //if (MemorialEntries[chEntry.characterID] != SelectedEntry)
        //    //    return;
        //    //ClearReport();
        //    //SelectedEntry = null;
        //}

        private void OnRowListItemSelectionChanged(CUCoreUIItem item)
        {
        }

        // listRow
        private void OnRowListCharButtonClicked(CUCoreUIItem item)
        {
        }
    }
}
