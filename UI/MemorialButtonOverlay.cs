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
    }
}
