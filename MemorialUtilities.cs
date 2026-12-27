using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Assertions;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using static MemorialScreen.MemorialEntry;

namespace MemorialScreen
{
    public class MemorialUtilities
    {
        static public readonly int MemorialAdaptiveButtonID = 69;
        static private readonly Rect MemorialScreenshotSize = new Rect(0, 0, 512, 512);
        static private readonly TextureFormat MemorialScreenshotFormat = TextureFormat.ARGB32;

        static public readonly string MemorialFilePath = UnityEngine.Application.persistentDataPath + "\\memorial.json";
        static public readonly string MemorialScreenshotsPath = UnityEngine.Application.persistentDataPath + "\\memorial_screenshots";

        static private readonly string BiomeArtPath = "BiomeIcon/";
        static private readonly string BiomeIdStringPrefix = "layertitle";
        static private readonly string LocalePrefixMoods = "moodrange";
        static private readonly string LocaleMindwiped = "moodrangewiped";
        static private readonly string LocaleHopeful = "moodrangeyethopeful";
        static private readonly int TotalNumberLayers = 12;
        
        /// <summary>
        /// Returns the "mental status" flavor text from the end of run report, depending on the type of run
        /// the provided entry had.
        /// </summary>
        /// <param name="entry"></param>
        /// <returns></returns>
        private string GetMoodRangeText(MemorialEntry entry)
        {
            string moodText = string.Empty;
            if (entry.subjectIsHollow)
                moodText = Locale.GetOther(LocaleMindwiped);
            else
            {
                moodText = Locale.GetOther($"{LocalePrefixMoods}{(int)entry.subjectLastMoodIndex}");
            }

            if (entry.subjectHadLastStand)
                moodText = moodText + Locale.GetOther(LocaleHopeful);
            return moodText;
        }

        /// <summary>
        /// For a given layer index returns the name string from the game text.
        /// </summary>
        /// <param name="idxLayer"></param>
        /// <returns></returns>
        static public string GetLayerName(int idxLayer)
        {
            if (idxLayer < 0 || idxLayer >= TotalNumberLayers)
                return null;
            return Locale.GetOther($"{BiomeIdStringPrefix}{idxLayer + 1}");
        }

        static public Sprite GetImageForLayer(int idxLayer)
        {
            if (idxLayer < 0 || idxLayer >= TotalNumberLayers)
                return null;
            return Resources.Load<Sprite>($"{BiomeArtPath}{idxLayer + 1}");
        }

        static public string GetSawIDFromSpeciesName(string name)
        {
            switch (name.ToLower())
            {
                case "experiment":
                    return "SAW-01";
                case "milky":
                    return "SAW-03";
                case "dune":
                    return "SAW-12";
            }
            return "SAW-DINGUS";
        }

        /// <summary>
        /// Takes the lowercase species nickname and returns the formated full species name^.
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        static public string GetSpeciesDisplayNameFromSpeciesName(string name)
        {
            return $"[{GetSawIDFromSpeciesName(name)}] \"{char.ToUpper(name[0])}{name.Substring(1)}\"";
        }

        /// <summary>
        /// Returns true if the memorial.json file exists already. Mainly used to chose to append or make a new file.
        /// </summary>
        /// <returns></returns>
        public static bool HasMemorialData()
        {
            return File.Exists(MemorialFilePath);
        }

        /// <summary>
        /// Loads to a dictionary all the memorial data from the memorial.json file.
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        public static Dictionary<string, MemorialEntry> LoadMemorialData(out Dictionary<string, MemorialEntry> data)
        {
            data = new Dictionary<string, MemorialEntry>();
            try
            {
                using (StreamReader sr = new StreamReader(MemorialFilePath))
                using (JsonReader jReader = new JsonTextReader(sr))
                {
                    JArray deserialized = (JArray)JToken.ReadFrom(jReader);
                    if (deserialized.Type != JTokenType.Array)
                        throw new Exception($"Expected a json array in the memorial file, but got a {deserialized.Type} instead");
                    int entryCounter = 0;
                    foreach(JToken jEntry in deserialized)
                    {
                        try
                        {
                            MemorialEntry newEntry = jEntry.ToObject<MemorialEntry>();
                            if (newEntry != null)
                            {
                                Debug.Log($"MemorialParsed : #{newEntry.subjectId}");
                                data.Add(newEntry.subjectId.ToString(), newEntry);
                            }
                        }
                        catch(Exception ex)
                        {
                            Debug.Log($"Skipping bad memorial entry in json file, entry number {entryCounter}!." + ex);
                            ConsoleScript.instance.LogToConsole($"Skipping bad memorial json entry in \"{MemorialFilePath}\", entry number {entryCounter}!");
                        }
                        ++entryCounter;
                    }


                }
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                ConsoleScript.instance.LogToConsole($"Failed to open \"{MemorialFilePath}\" file with memorial data!");
            }
            return data;
        }

        /// <summary>
        /// Writes a dictionnary of memorial entries to the memorial json file.
        /// </summary>
        /// <param name="data"></param>
        public static void SaveMemorialData(Dictionary<string, MemorialEntry> data)
        {
            JsonSerializer myTokenSerializer = new JsonSerializer();
            JArray jarrout = new JArray();
            myTokenSerializer.Formatting = Formatting.Indented;

            using (JTokenWriter myTokenWriter = new JTokenWriter(jarrout))
            {
                foreach (var entry in data)
                {
                    myTokenSerializer.Serialize(myTokenWriter, entry.Value); //Only write the value
                }
            }

            try
            {
                //After written to LINQ we can write to a file so everything is tucked in a JArray nicely
                using (StreamWriter sw = new StreamWriter(MemorialFilePath))
                using (JsonWriter jsonWriter = new JsonTextWriter(sw))
                {
                    myTokenSerializer.Serialize(jsonWriter, jarrout);
                }
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                ConsoleScript.instance.LogToConsole($"Failed to write memorial data to \"{MemorialFilePath}\"!");
            }
        }

        /// <summary>
        /// Takes a picture of the player sprite during the main game, named after the id of the character, and output it to the memorial screenshot folder.
        /// </summary>
        /// <param name="myCharacter"></param>
        public static void GenerateCharacterPic(Body myCharacter)
        {
            Assert.IsNotNull(myCharacter);

            GameObject myPlayerPrefab = myCharacter.gameObject;
            //int oldLayer = myPlayerPrefab.layer;
            RenderTexture myRenderTexture = null;
            GameObject myCameraObject = new GameObject("tempRenderCam");
            SceneManager.MoveGameObjectToScene(myCameraObject, SceneManager.GetActiveScene());
            Camera myCamera = myCameraObject.AddComponent<Camera>();
            Texture2D myTex = new Texture2D((int)MemorialScreenshotSize.width, (int)MemorialScreenshotSize.height, MemorialScreenshotFormat, false);
            var uacCam = myCamera.GetUniversalAdditionalCameraData();
            bool oldPostProcess = uacCam.renderPostProcessing;
            //Renderer2DData myRenderData = null;

            //Light2D extraLight = myCameraObject.AddComponent<Light2D>();

            byte[] outPng = null;
            GameObject los = GameObject.Find("LineOfSight");
            GameObject fog = GameObject.Find("Fog");
            GameObject rain = GameObject.Find("Rain");

            float oldAmbientIntensity = WorldGeneration.world.ambientLight.intensity;
            try
            {
                //Make sure we can actually see something in the picture
                if(WorldGeneration.world.ambientLight.intensity < 0.15f)
                    WorldGeneration.world.ambientLight.intensity = 0.15f;

                myRenderTexture = new RenderTexture((int)MemorialScreenshotSize.width, (int)MemorialScreenshotSize.height, 32, RenderTextureFormat.ARGB32);
                //extraLight.color = Color.white;
                //extraLight.intensity = 0.4f;
                //extraLight.falloffIntensity = 0.125f;
                //extraLight.pointLightInnerRadius = 400.0f;
                //extraLight.pointLightOuterRadius = 800.0f;
                //extraLight.lightType = Light2D.LightType.Point;
                //extraLight.shadowsEnabled = false;
                //extraLight.enabled = true;

                //Configure the camera
                myCamera.enabled = false;
                myCamera.orthographic = true;
                myCamera.forceIntoRenderTexture = true;
                myCamera.orthographicSize = 7;
                myCamera.backgroundColor = new Color { a = 0 };
                myCamera.cullingMask = (myCamera.cullingMask & ~LayerMask.GetMask(["UI"])); //Hide the UI layer (layer 5)
                myCamera.targetTexture = myRenderTexture;

                //Turn off screenspace shaders for health effects so we get a clean picture (Pain,consciousness, cold, etc..)
                RendererHack.DisableAllFullscreenFeatureShaders();
                //myRenderData = RendererHack.GetCurrentRenderer2DData();
                //foreach (FullScreenPassRendererFeature ft in myRenderData.rendererFeatures)
                //    ft.SetActive(false);
                //Make all the misc overlays laid over the game world disapear.
                GlobalDark.main.gameObject.SetActive(false);
                //if (los != null)
                //    los.SetActive(false);
                if (fog != null)
                    fog.SetActive(false);
                if (rain != null)
                    rain.SetActive(false);
                //uacCam.SetRenderer(1);
                //var defaultRenderer = UniversalRenderPipeline.asset.scriptableRenderer;
                //defaultRenderer


                uacCam.renderPostProcessing = false;


                //PlayerCamera.main.volume.enabled = false;

                //Setup the Camera
                myCameraObject.transform.SetParent(myPlayerPrefab.transform, false);

                Vector3 charPos = myPlayerPrefab.transform.position;
                myCameraObject.transform.position = new Vector3(charPos.x, charPos.y, charPos .z - 10);
                myCamera.Render();

                RenderTexture.active = myRenderTexture;
                myTex.ReadPixels(MemorialScreenshotSize, 0, 0);
                myTex.Apply();
                

                outPng = myTex.EncodeToPNG();
            }
            finally
            {
                //Finally block here to ensure we don't leave the game in a fucked up state if there's an error
                WorldGeneration.world.ambientLight.intensity = oldAmbientIntensity;

                //Cleanup
                uacCam.renderPostProcessing = oldPostProcess;
                if (RenderTexture.active == myRenderTexture)
                    RenderTexture.active = null;
                myCamera.targetTexture = null;
                myCamera = null;
                if(myRenderTexture)
                    UnityEngine.Object.DestroyImmediate(myRenderTexture);
                UnityEngine.Object.DestroyImmediate(myCameraObject);
                UnityEngine.Object.DestroyImmediate(myTex);

                //Toggle screenspace shaders back on (Pain,consciousness, cold, etc..)
                RendererHack.EnableAllFullscreenFeatureShaders();
                //foreach (FullScreenPassRendererFeature ft in myRenderData.rendererFeatures)
                //    ft.SetActive(true);
                GlobalDark.main.gameObject.SetActive(true);
                //if (los != null)
                //    los.SetActive(true);
                if (fog != null)
                    fog.SetActive(true);
                if (rain != null)
                    rain.SetActive(false);
            }

            try
            {
                if (!Directory.Exists(MemorialScreenshotsPath))
                    Directory.CreateDirectory(MemorialScreenshotsPath);
                File.WriteAllBytes(Path.Combine(MemorialScreenshotsPath, $"{WoundView.specimenId.ToString()}.png"), outPng);
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                ConsoleScript.instance.LogToConsole($"Failed writing screenshot to {MemorialScreenshotsPath}.");
            }

        }

        /// <summary>
        /// Returns true if there is a memorial screenshot matching the character id
        /// </summary>
        /// <param name="charID"></param>
        /// <returns></returns>
        public static bool HasCharacterScreenshot(int charID)
        {
            return File.Exists(Path.Combine(MemorialScreenshotsPath, $"{charID}.png"));
        }

        /// <summary>
        /// Load into a sprite the memorial screenshot matching the character id
        /// </summary>
        /// <param name="charID"></param>
        /// <returns></returns>
        /// <exception cref="Exception"></exception>
        public static Sprite GetCharacterPic(int charID)
        {
            if (HasCharacterScreenshot(charID))
            {
                ConsoleScript.instance.LogToConsole($"Loading character #{charID} memorial picture from {MemorialScreenshotsPath}.");
                Debug.Log($"Loading character #{charID} memorial picture from {MemorialScreenshotsPath}.");
                byte[] myImage = File.ReadAllBytes(Path.Combine(MemorialScreenshotsPath, $"{charID}.png"));
                Texture2D actuallyTex = new Texture2D((int)MemorialScreenshotSize.width, (int)MemorialScreenshotSize.height, MemorialScreenshotFormat, false);
                if (ImageConversion.LoadImage(actuallyTex, myImage))
                {
                    return Sprite.Create(actuallyTex, MemorialScreenshotSize, new Vector2(0.5f, 0.5f));
                }
                else
                    throw new Exception("Can't parse image");
            }
            return null;
            //return CUCoreLib.Helpers.AssetLoader.LoadSpriteFromFile(Path.Combine(MemorialScreenshotsPath, $"{charID}.png"));
        }

        /// <summary>
        /// Delete the screenshot for the specified character if there are any.
        /// </summary>
        /// <param name="charID"></param>
        public static void DeleteCharScreenshot(int charID)
        {
            if (!HasCharacterScreenshot(charID))
                return;
            ConsoleScript.instance.LogToConsole($"Deleting character #{charID}'s memorial picture from {MemorialScreenshotsPath}.");
            Debug.Log($"Deleting character #{charID}'s memorial picture from {MemorialScreenshotsPath}.");
            try
            {
                File.Delete(Path.Combine(MemorialScreenshotsPath, $"{charID}.png"));
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                ConsoleScript.instance.LogToConsole($"Couldn't delete memorial picture. {ex.ToString()}");
            }
        }

        /// <summary>
        /// Appends the given memorial data to the memorial data file. Creates the file if it doesn't exist.
        /// </summary>
        /// <param name="toAppend">The memorial entry to be appened to the file.</param>
        public static void AppendToMemorialData(MemorialEntry toAppend)
        {
            //Read memorial
            Dictionary<string, MemorialEntry> existingMemorial = null;
            if (MemorialUtilities.HasMemorialData())
                MemorialUtilities.LoadMemorialData(out existingMemorial);
            else
                existingMemorial = new Dictionary<string, MemorialEntry>();

            ConsoleScript.instance.LogToConsole($"Appending memorial entry for {toAppend.subjectSpecies}-#{toAppend.subjectId}.");
            Debug.Log($"Appending memorial entry for {toAppend.subjectSpecies}-#{toAppend.subjectId}.");

            if (existingMemorial.ContainsKey(toAppend.subjectId.ToString()))
            {
                ConsoleScript.instance.LogToConsole($"Found an existing subject ID for the newly inserted entry {toAppend.subjectSpecies}-#{toAppend.subjectId}.Target will be overwritten!");
                Debug.Log($"Found an existing subject ID for the newly inserted entry {toAppend.subjectSpecies}-#{toAppend.subjectId}.Target will be overwritten!");
            }

            //Append new memorial
            existingMemorial.Add(toAppend.subjectId.ToString(), toAppend);

            //Save memorial
            MemorialUtilities.SaveMemorialData(existingMemorial);
            
        }

        /// <summary>
        /// Actual code for the hook into PlayerCamera.EndSequence().
        /// Grab as many details as possible from our character before it ceases to exist and save it to the memorial.
        /// </summary>
        /// <param name="type"></param>
        /// <param name="playerChar"></param>
        public static void HookEndSequence(int type, Body playerChar)
        {
            MemorialEntry newEntry = new MemorialEntry();

            newEntry.runEndType = (eRunEndType)type;
            newEntry.cargoMissionTime = TimeSpan.FromSeconds((double)WorldGeneration.TotalRunTime()).ToString("hh\\:mm\\:ss");
            newEntry.cargoMissionReportDate = "2XXX-" + DateTime.Now.ToString("MM-dd-HH-mm-ss");
            newEntry.cargoMissionCalories = PlayerCamera.main.caloriesConsumed;
            newEntry.cargoMissionDepth = WorldGeneration.world.TotalDepthString().ToUpper();

            //This char type value differ from all the other ways they're indexed, so gonna put this here.
            switch (playerChar.charType)
            {
                case 0:
                    newEntry.subjectSpecies = "experiment";
                    break;
                case 1:
                    newEntry.subjectSpecies = "milky";
                    break;
                case 2:
                    newEntry.subjectSpecies = "dune";
                    break;
                default:
                    throw new Exception($"Got unknown charType id: {playerChar.charType}");
            }

            newEntry.subjectHeight = WoundView.view.cInfo[0];
            newEntry.subjectAge = WoundView.view.cInfo[1];
            newEntry.subjectId = WoundView.view.cInfo[2];
            newEntry.subjectLastLocationId = WorldGeneration.world.biomeDepth;
            newEntry.subjectChipped = !WorldGeneration.unchipped;

            //Bunch of magic numbers from the decompiler for calculating weight in the medical hud
            float weightCalculated = Units.ConvertWeight(playerChar.weightOffset * 0.34f + 50f + playerChar.weightVisualOffset);
            newEntry.subjectWeight = (float)Math.Round(weightCalculated, 1);
            // saveInfo.cVer = WoundView.view.cInfo[3];

            //Player stats
            newEntry.subjectStrength = playerChar.skills.STR;
            newEntry.subjectResilience = playerChar.skills.RES;
            newEntry.subjectIntelligence = playerChar.skills.INT;

            //Copy of the code to determine the mental status flavor text from the localization
            string stringKey = "moodrange";
            newEntry.subjectLastMoodIndex = (eMoodRanges)Mathf.RoundToInt(playerChar.AverageHappiness() * 0.1f);
            string stringKeyHappy = (playerChar.mindWipe ? "wiped" : ((int)newEntry.subjectLastMoodIndex).ToString());
            string localizedStatusKey = $"{stringKey}{stringKeyHappy}";
            if (playerChar.succesfullyRolledLastStand)
                localizedStatusKey += Locale.GetOther("moodrangeyethopeful");
            newEntry.subjectMentalStatus = (Locale.GetOther(localizedStatusKey)).ToUpper();

            //Clamp within the limits
            if ((int)newEntry.subjectLastMoodIndex > (int)eMoodRanges.Ecstatic)
                newEntry.subjectLastMoodIndex = eMoodRanges.Ecstatic;
            else if ((int)newEntry.subjectLastMoodIndex < (int)eMoodRanges.Suicidal)
                newEntry.subjectLastMoodIndex = eMoodRanges.Suicidal;

            newEntry.subjectHadLastStand = playerChar.succesfullyRolledLastStand;
            newEntry.subjectIsHollow = playerChar.mindWipe;

            //Save the state of all the limbs
            List<LimbSaveState> limbstates = new();
            for (int i = 0; i < playerChar.limbs.Length; ++i)
            {
                LimbSaveState newLimbState = new();
                Limb ALimb = playerChar.limbs[i];
                newLimbState.fullname = ALimb.fullName;
                newLimbState.prosthethic = ALimb.prostheticInfo.hasProsthetic ? ALimb.prostheticInfo.itemId : null;
                newLimbState.skinHealth = ALimb.skinHealth;
                newLimbState.muscleHealth = ALimb.muscleHealth;
                newLimbState.painAmount = ALimb.pain;
                newLimbState.infectionAmount = ALimb.infectionAmount;
                newLimbState.bleedAmount = ALimb.bleedAmount;
                newLimbState.hasShrapnel = ALimb.hasShrapnel;
                newLimbState.isDislocated = ALimb.dislocated;
                newLimbState.isBroken = ALimb.broken;
                newLimbState.isDismembered = ALimb.dismembered;
                newLimbState.isSplinted = ALimb.splinted;
                limbstates.Add(newLimbState);
            }
            newEntry.limbState = limbstates.ToArray();

            //Save all the moodles being displayed
            List<MoodleSaveState> mlist = new();
            foreach (Moodle thingie in MoodleManager.main.transform.GetComponentsInChildren<Moodle>())
            {
                if (thingie.enabled)
                {
                    MoodleSaveState newMoodle = new();
                    newMoodle.name = thingie.name;

                    //Split the number at the end from the icon name
                    Regex grabNum = new Regex(@"(\d)");
                    string[] typeIntensity = grabNum.Split(thingie.type);

                    if (typeIntensity.Length >= 1)
                        newMoodle.type = typeIntensity[0];
                    if (typeIntensity.Length >= 2 && !string.IsNullOrWhiteSpace(typeIntensity[1]))
                        newMoodle.intensity = int.Parse(typeIntensity[1]);
                    mlist.Add(newMoodle);
                }
            }
            newEntry.moodleState = mlist.ToArray();

            //Fill in the ending text from the localization
            switch (type)
            {
                case 0: //Death
                    newEntry.cargoMissionStatus = Locale.GetOther("endscreenunresolved");
                    newEntry.subjectPhysicalStatus = Locale.GetOther("endscreendeceased");
                    break;
                case 1: //Biopod End
                    newEntry.cargoMissionStatus = Locale.GetOther("endscreenresolved");
                    newEntry.subjectPhysicalStatus = Locale.GetOther("endscreenexamination");
                    break;
                case 2: //Escape End
                    newEntry.cargoMissionStatus = Locale.GetOther("endscreenescape");
                    newEntry.subjectPhysicalStatus = Locale.GetOther("endscreenunknown");
                    break;
                case 3: //Merc End
                    newEntry.cargoMissionStatus = Locale.GetOther("endscreenfailure");
                    newEntry.subjectPhysicalStatus = Locale.GetOther("endscreenmerc");
                    break;
            }

            ConsoleScript.instance.LogToConsole($"End run hook now saving memorial data.");
            //Append the new entry
            MemorialUtilities.AppendToMemorialData(newEntry);

            ConsoleScript.instance.LogToConsole($"End run hook now taking a screenshot. Smile!");
            //Take a picture of the character sprite
            MemorialUtilities.GenerateCharacterPic(playerChar);
        }
    }
}
