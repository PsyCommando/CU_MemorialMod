using CUCoreLib.Helpers;
using System.Collections;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MemorialScreen
{
    /// <summary>
    /// Helper class to spawn the memorial button main menu button when the main menu is displayed.
    /// </summary>
    public sealed class MemorialButtonOverlay
    {
        private static System.Lazy<MemorialButtonOverlay> _instance = new(() => new MemorialButtonOverlay());
        public static MemorialButtonOverlay Instance => _instance.Value;

        private CUCoreUIScreen screen;

        public bool IsOpen => screen != null && screen.IsOpen;

        public static readonly int ButtonPanelDefaultX = 0;
        public static readonly int ButtonPanelDefaultY = 0;

        /// <summary>
        /// A static preferred position since, we do not want to instantiate the singleton when we register the settings.
        /// </summary>
        private static Vector2Int _preferredPosition = new Vector2Int(ButtonPanelDefaultX, ButtonPanelDefaultY);

        /// <summary>
        /// Accessor for the preferred X position tp dîsplay the button panel at. Meant to be used by the settings system.
        /// </summary>
        public static int PreferredPositionX 
        {
            get => _preferredPosition.x;
            set 
            {
                _preferredPosition.x = value;
                //Make sure the instance updates if it's being displayed
                if (_instance.IsValueCreated && Instance.screen != null && Instance.PanelMemorial != null)
                    Instance.SetPanelPosition(_preferredPosition);
            }
        }

        /// <summary>
        /// Accessor for the preferred Y position to display the button panel at. Meant to be used by the settings system.
        /// </summary>
        public static int PreferredPositionY 
        {
            get => _preferredPosition.y;
            set 
            {
                _preferredPosition.y = value;
                //Make sure the instance updates if it's being displayed
                if (_instance.IsValueCreated && Instance.screen != null && Instance.PanelMemorial != null)
                    Instance.SetPanelPosition(_preferredPosition);
            }
        }

        public static readonly int ButtonPanelWidth = 250;
        public static readonly int ButtonPanelHeight = 100;

        /// <summary>
        /// Don't make more instances
        /// </summary>
        private MemorialButtonOverlay()
        { }


        /// <summary>
        /// Coroutine waiting for the mainmenu to load and CUCore lib to load as well before attaching us in the scene
        /// </summary>
        /// <returns></returns>
        public IEnumerator Attach()
        {
            yield return CUCoreUtils.AwaitMainMenu();
            Open();
        }

        public void Open()
        {
            if (IsOpen) 
                return;
            screen = CUCoreUI.Open(CUCoreUI.LoadEmbedded("MemorialButtonOverlay.cclui.json"), this);
            PanelMemorial.gameObject.transform.SetParent(MenuParallax.instance.gameObject.transform);
            //Make sure the panel prefered position is updated.
            SetPanelPosition(_preferredPosition);
        }

        public void Close()
        {
            screen?.Close();
        }

        private Image PanelMemorial => screen.Get<Image>("panelMemorial");
        private Button BtnOpenMemorial => screen.Get<Button>("btnOpenMemorial");

        // btnOpenMemorial
        private void OnButtonMemorialClicked()
        {
            MemorialMenu.Instance.Open();
        }

        /// <summary>
        /// Sets the position of the panel to the given Vector2.
        /// </summary>
        /// <param name="newpos"></param>
        private void SetPanelPosition(Vector2 newpos)
        {
            PanelMemorial.transform.position = newpos;
        }

        private Vector2 GetPanelPosition()
        {
            return PanelMemorial.transform.position;
        }
    }
}
