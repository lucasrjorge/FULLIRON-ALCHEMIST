using System.Collections.Generic;
using System.Text;
using Fulliron.Alchemy;
using UnityEditor;
using UnityEngine;

namespace Fulliron.Alchemy.Editor
{
    public static class AlchemyDataTools
    {
        const string DatabasePath = "Assets/FullironAlchemist/Data/AlchemyDatabase.asset";
        const string NameTablePath = "Assets/FullironAlchemist/Data/ComponentNameTable.asset";

        [MenuItem("Fulliron/Data/Validar Banco e Nomes")]
        public static void ValidateData()
        {
            var database = LoadDatabase();
            if (database == null)
                return;

            database.Validate();

            var table = LoadNameTable(database);
            if (table != null)
                ValidateNameTable(database, table);

            int missingResults = 0;
            if (database.reactionRecipes != null)
            {
                for (int i = 0; i < database.reactionRecipes.Count; i++)
                {
                    var recipe = database.reactionRecipes[i];
                    if (recipe == null)
                        continue;
                    if (string.IsNullOrWhiteSpace(recipe.id))
                        Debug.LogWarning($"[Fulliron] Receita {i} sem id.", recipe);
                    if (recipe.result == null && string.IsNullOrWhiteSpace(recipe.resultComponentId))
                    {
                        missingResults++;
                        Debug.LogWarning($"[Fulliron] Receita '{recipe.id}' sem resultado.", recipe);
                    }
                }
            }

            int totalComponents = database.components != null ? database.components.Count : 0;
            int totalRecipes = database.reactionRecipes != null ? database.reactionRecipes.Count : 0;
            int totalProfiles = database.processingProfiles != null ? database.processingProfiles.Count : 0;
            Debug.Log($"[Fulliron] Dados: {totalComponents} componentes, {totalProfiles} perfis, {totalRecipes} receitas, {missingResults} receitas sem resultado.");
        }

        [MenuItem("Fulliron/Data/Preencher Nomes Faltantes")]
        public static void FillMissingNames()
        {
            var database = LoadDatabase();
            if (database == null)
                return;

            var table = LoadNameTable(database);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<ComponentNameTable>();
                AssetDatabase.CreateAsset(table, NameTablePath);
                database.componentNames = table;
                EditorUtility.SetDirty(database);
            }

            if (table.entries == null)
                table.entries = new List<ComponentNameTable.Entry>();

            var existing = new HashSet<string>();
            for (int i = 0; i < table.entries.Count; i++)
            {
                var entry = table.entries[i];
                if (entry != null && !string.IsNullOrWhiteSpace(entry.key))
                    existing.Add(entry.key);
            }

            int added = 0;
            if (database.components != null)
            {
                for (int i = 0; i < database.components.Count; i++)
                {
                    var component = database.components[i];
                    if (component == null || string.IsNullOrWhiteSpace(component.Id))
                        continue;
                    if (!existing.Add(component.Id))
                        continue;

                    table.entries.Add(new ComponentNameTable.Entry
                    {
                        key = component.Id,
                        displayName = component.DisplayName
                    });
                    added++;
                }
            }

            EditorUtility.SetDirty(table);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Fulliron] Nomes: {added} entrada(s) adicionada(s) à {NameTablePath}.");
        }

        [MenuItem("Fulliron/Data/Aplicar Nomes da Tabela")]
        public static void ApplyNameTable()
        {
            var database = LoadDatabase();
            if (database == null)
                return;

            var table = LoadNameTable(database);
            if (table == null)
                return;

            int applied = 0;
            if (database.components != null)
            {
                for (int i = 0; i < database.components.Count; i++)
                {
                    var component = database.components[i];
                    if (component == null)
                        continue;

                    string name = table.Resolve(component.Id, null);
                    if (string.IsNullOrWhiteSpace(name) || name == component.DisplayName)
                        continue;

                    var serialized = new SerializedObject(component);
                    serialized.FindProperty("displayName").stringValue = name;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(component);
                    applied++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Fulliron] Nomes: {applied} componente(s) renomeado(s) pela tabela.");
        }

        [MenuItem("Fulliron/Data/Listar IDs de Componentes")]
        public static void ListComponentIds()
        {
            var database = LoadDatabase();
            if (database == null || database.components == null)
                return;

            var builder = new StringBuilder();
            builder.AppendLine("[Fulliron] Componentes:");
            for (int i = 0; i < database.components.Count; i++)
            {
                var component = database.components[i];
                if (component == null)
                    continue;
                builder.AppendLine(component.Id + " | " + component.DisplayName);
            }

            Debug.Log(builder.ToString());
        }

        static void ValidateNameTable(AlchemyDatabase database, ComponentNameTable table)
        {
            if (table.entries == null)
                return;

            var keys = new HashSet<string>();
            for (int i = 0; i < table.entries.Count; i++)
            {
                var entry = table.entries[i];
                if (entry == null)
                    continue;
                if (string.IsNullOrWhiteSpace(entry.key))
                {
                    Debug.LogWarning("[Fulliron] Nome: entrada sem key.", table);
                    continue;
                }
                if (!keys.Add(entry.key))
                    Debug.LogWarning($"[Fulliron] Nome: key duplicada '{entry.key}'.", table);
                if (string.IsNullOrWhiteSpace(entry.displayName))
                    Debug.LogWarning($"[Fulliron] Nome: key '{entry.key}' sem displayName.", table);
                if (database.FindComponent(entry.key) == null)
                    Debug.LogWarning($"[Fulliron] Nome: key '{entry.key}' não existe no banco.", table);
            }
        }

        static AlchemyDatabase LoadDatabase()
        {
            var database = AssetDatabase.LoadAssetAtPath<AlchemyDatabase>(DatabasePath);
            if (database == null)
                Debug.LogError("[Fulliron] Banco não encontrado em " + DatabasePath);
            return database;
        }

        static ComponentNameTable LoadNameTable(AlchemyDatabase database)
        {
            if (database != null && database.componentNames != null)
                return database.componentNames;

            return AssetDatabase.LoadAssetAtPath<ComponentNameTable>(NameTablePath);
        }
    }
}
