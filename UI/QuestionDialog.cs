using CUCoreLib.Helpers;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Device;
using UnityEngine.UI;

namespace MemorialScreen
{
    // Embed the exported layout JSON in your mod DLL, e.g. in the .csproj
    //   <EmbeddedResource Include="UI\QuestionDialog.cclui.json" />
    public sealed class QuestionDialog
    {
        private CUCoreUIScreen screen;

        public bool IsOpen => screen != null && screen.IsOpen;

        private Action ConfirmMethod;
        private Action CancelMethod;

        /// <summary>
        /// Helper static coroutine to display a question dialog.Will wait until the dialog closes.
        /// </summary>
        /// <param name="question"></param>
        /// <param name="parent"></param>
        /// <param name="onConfirm"></param>
        /// <param name="onCancel"></param>
        /// <returns></returns>
        public static IEnumerator DisplayQuestionDialog(string question, GameObject parent, Action onConfirm, Action onCancel)
        {
            QuestionDialog qdiag = new QuestionDialog();
            qdiag.Open();
            qdiag.DialogText.text = question;
            qdiag.DialogConfirm.gameObject.transform.SetParent(parent.transform);
            qdiag.ConfirmMethod = onConfirm;
            qdiag.CancelMethod = onCancel;
            yield return null;
            WaitUntil myWait = new WaitUntil(() => { return !qdiag.IsOpen; });
            yield return myWait;
        }

        public void Open()
        {
            if (IsOpen) return;
            screen = CUCoreUI.Open(CUCoreUI.LoadEmbedded("QuestionDialog.cclui.json"), this);
        }

        public void Close()
        {
            ConfirmMethod = null;
            CancelMethod = null;
            DialogConfirm?.gameObject.transform.SetParent(null);
            screen?.Close();
        }

        private TextMeshProUGUI DialogText => screen.Get<TextMeshProUGUI>("dialogText");
        private Button ButtonConfirm => screen.Get<Button>("buttonConfirm");
        private Button ButtonCancel => screen.Get<Button>("buttonCancel");
        private Image DialogConfirm => screen.Get<Image>("dialogConfirm");

        // buttonConfirm
        private void OnConfirm()
        {
            ConfirmMethod?.Invoke();
            Close();
        }

        // buttonCancel
        private void OnCancel()
        {
            CancelMethod?.Invoke();
            Close();
        }
    }
}
