using TMPro;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class GrimoireHintPanel : MonoBehaviour
    {
        [SerializeField] TMP_Text text;
        [SerializeField] Transform panel;
        [SerializeField] Camera viewCamera;

        public void Build(TMP_FontAsset font, Material backgroundMaterial, Color textColor)
        {
            if (text == null)
                text = GetComponentInChildren<TMP_Text>(true);
            if (panel == null)
                panel = transform;

            if (text != null)
                return;

            var background = GameObject.CreatePrimitive(PrimitiveType.Cube);
            background.name = "Fundo";
            Destroy(background.GetComponent<Collider>());
            background.transform.SetParent(transform, false);
            background.transform.localPosition = new Vector3(0f, 0f, -0.002f);
            background.transform.localScale = new Vector3(0.19f, 0.082f, 0.003f);
            var renderer = background.GetComponent<Renderer>();
            renderer.sharedMaterial = backgroundMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var textGo = new GameObject("Texto", typeof(RectTransform));
            textGo.transform.SetParent(transform, false);
            textGo.transform.localPosition = new Vector3(0f, 0f, 0.0015f);
            textGo.transform.localRotation = Quaternion.identity;
            textGo.transform.localScale = Vector3.one;

            var tmp = textGo.AddComponent<TextMeshPro>();
            tmp.font = font != null ? font : TMP_Settings.defaultFontAsset;
            tmp.fontSize = 0.052f;
            tmp.text = string.Empty;
            tmp.color = textColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = true;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.rectTransform.sizeDelta = new Vector2(0.175f, 0.072f);
            tmp.ForceMeshUpdate();

            var textRenderer = textGo.GetComponent<MeshRenderer>();
            if (textRenderer != null && tmp.font != null)
                textRenderer.sharedMaterial = tmp.font.material;

            text = tmp;
            gameObject.SetActive(false);
        }

        public void Show(string message, Vector3 worldPosition)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                Hide();
                return;
            }

            if (viewCamera == null)
                viewCamera = Camera.main;

            gameObject.SetActive(true);
            transform.position = worldPosition;

            if (text != null)
                text.text = message;

            FaceCamera();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            FaceCamera();
        }

        void FaceCamera()
        {
            if (viewCamera == null)
                viewCamera = Camera.main;
            if (viewCamera == null)
                return;

            Vector3 toCamera = viewCamera.transform.position - transform.position;
            if (toCamera.sqrMagnitude < 0.0001f)
                return;

            transform.rotation = Quaternion.LookRotation(toCamera, Vector3.up);
        }
    }
}
