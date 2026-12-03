using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Fulliron.Alchemy
{
    public class LabPersistence : MonoBehaviour
    {
        [SerializeField] string saveKey = "fulliron.lab.v1";
        [SerializeField] AlchemyDatabase database;
        [SerializeField] AlchemicalItem itemPrefab;
        [SerializeField] BreakableGlassCase glassCase;

        [Serializable]
        class ComponentSnapshot
        {
            public string id;
            public string displayName;
            public string description;
            public int defaultState;
            public int tags;
            public Color color;
            public string lineageId;
            public int processStage;
            public int processedBy;
            public bool primary;
        }

        [Serializable]
        class ItemSnapshot
        {
            public ComponentSnapshot component;
            public int state;
            public Vector3 position;
            public Quaternion rotation;
        }

        [Serializable]
        class LabSave
        {
            public List<ItemSnapshot> items = new List<ItemSnapshot>();
            public bool glassBroken;
            public Vector3 wandPosition;
            public Quaternion wandRotation;
        }

        void Start()
        {
            if (glassCase == null)
                glassCase = UnityEngine.Object.FindAnyObjectByType<BreakableGlassCase>();

            StartCoroutine(LoadRoutine());
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                Save();
        }

        void OnApplicationQuit()
        {
            Save();
        }

        IEnumerator LoadRoutine()
        {
            yield return null;
            Load();
        }

        [ContextMenu("Debug/Salvar laboratório")]
        public void Save()
        {
            if (itemPrefab == null)
                return;

            var save = new LabSave();
            var items = UnityEngine.Object.FindObjectsByType<AlchemicalItem>(FindObjectsSortMode.None);

            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                if (item == null || item.Component == null)
                    continue;
                if (item.GetComponentInParent<ShelfRow>() != null)
                    continue;

                var transform = item.transform;
                save.items.Add(new ItemSnapshot
                {
                    component = Snapshot(item.Component),
                    state = (int)item.State,
                    position = transform.position,
                    rotation = transform.rotation
                });
            }

            if (glassCase != null)
            {
                save.glassBroken = glassCase.IsBroken;
                if (glassCase.Contents != null)
                {
                    save.wandPosition = glassCase.Contents.position;
                    save.wandRotation = glassCase.Contents.rotation;
                }
            }

            PlayerPrefs.SetString(saveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
            PrototypeLog.Log($"Laboratório: {save.items.Count} item(ns) salvo(s).");
        }

        [ContextMenu("Debug/Carregar laboratório")]
        public void Load()
        {
            if (database == null || itemPrefab == null)
                return;
            if (!PlayerPrefs.HasKey(saveKey))
                return;

            var save = JsonUtility.FromJson<LabSave>(PlayerPrefs.GetString(saveKey));
            if (save == null || save.items == null)
                return;

            var existing = UnityEngine.Object.FindObjectsByType<AlchemicalItem>(FindObjectsSortMode.None);
            for (int i = 0; i < existing.Length; i++)
            {
                var item = existing[i];
                if (item == null)
                    continue;
                if (item.GetComponentInParent<ShelfRow>() != null)
                    continue;
                Destroy(item.gameObject);
            }

            for (int i = 0; i < save.items.Count; i++)
            {
                var snapshot = save.items[i];
                if (snapshot == null || snapshot.component == null)
                    continue;

                var component = database.GetOrCreateRuntimeComponent(
                    snapshot.component.id,
                    snapshot.component.displayName,
                    snapshot.component.description,
                    (ComponentState)snapshot.component.defaultState,
                    (EffectTag)snapshot.component.tags,
                    snapshot.component.color,
                    snapshot.component.lineageId,
                    snapshot.component.processStage,
                    (ProcessType)snapshot.component.processedBy);

                if (component == null)
                    continue;

                var prefab = component.VisualPrefab != null ? component.VisualPrefab : itemPrefab;
                var instance = Instantiate(prefab, snapshot.position, snapshot.rotation);
                instance.SetData(component, (ComponentState)snapshot.state);
            }

            if (glassCase != null)
            {
                if (save.glassBroken)
                {
                    glassCase.SetBrokenState(true);
                    if (glassCase.Contents != null)
                        glassCase.Contents.SetPositionAndRotation(save.wandPosition, save.wandRotation);
                }
                else
                {
                    glassCase.ResetCase();
                }
            }

            PrototypeLog.Log($"Laboratório: {save.items.Count} item(ns) carregado(s).");
        }

        [ContextMenu("Debug/Limpar save do laboratório")]
        public void ClearSave()
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
            PrototypeLog.Log("Laboratório: save limpo.");
        }

        static ComponentSnapshot Snapshot(AlchemicalComponent component)
        {
            return new ComponentSnapshot
            {
                id = component.Id,
                displayName = component.DisplayName,
                description = component.Description,
                defaultState = (int)component.DefaultState,
                tags = (int)component.Tags,
                color = component.Tint,
                lineageId = component.LineageId,
                processStage = component.ProcessStage,
                processedBy = (int)component.ProcessedBy,
                primary = component.IsPrimary
            };
        }
    }
}

