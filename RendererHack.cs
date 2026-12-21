using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MemorialScreen
{
    public class RendererHack
    {
        /// <summary>
        /// An absolutely cursed way to get the render pipeline settings to disable temporarily the forced screenspace shaders 
        /// so we can take an actual picture of the sprite. I wish unity offered an easy/obvious way to temporarily disabled those easily.
        /// The alternative was to access each shaders set their parameters to default and somehow prevent the gamecode from setting the values back again.
        /// </summary>
        /// <returns></returns>
        public static Renderer2DData GetCurrentRenderer2DData()
        {
            var renderPipelineAsset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (renderPipelineAsset != null)
            {
                FieldInfo cursedFieldInfo = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.Instance | BindingFlags.NonPublic);
                var fieldValue = cursedFieldInfo?.GetValue(renderPipelineAsset);
                if (fieldValue is ScriptableRendererData[])
                {
                    ScriptableRendererData[] rndrdtalst = fieldValue as ScriptableRendererData[];
                    foreach (var aData in rndrdtalst)
                    {
                        Renderer2DData theDataWeWant = aData as Renderer2DData;
                        if (theDataWeWant != null)
                        {
                            return theDataWeWant;
                        }
                    }
                }
            }
            return null;
        }



        public static void DisableAllFullscreenFeatureShaders()
        {
            Renderer2DData myRendererData = RendererHack.GetCurrentRenderer2DData();
            foreach (FullScreenPassRendererFeature ft in myRendererData.rendererFeatures)
                ft.SetActive(false);
        }

        public static void EnableAllFullscreenFeatureShaders()
        {
            Renderer2DData myRendererData = RendererHack.GetCurrentRenderer2DData();
            foreach (FullScreenPassRendererFeature ft in myRendererData.rendererFeatures)
                ft.SetActive(true);
        }
    }
}
