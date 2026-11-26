// Le lox n'a pas de LevelEffects : un lox étoilé ressemble à un lox normal. On lui en ajoute un, comme celui du
// loup. LevelEffects met à l'échelle son propre transform et règle _Hue, _Saturation et _Value sur le premier
// matériau de m_mainRender. Il va donc sur l'enfant de la racine qui contient le maillage principal (« Visual »),
// pour que le squelette et le maillage grandissent ensemble.
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;
using UnityEngine;

namespace EmeraudeFaune
{
    static class LoxLooks
    {
        static readonly string[] ColorProperties = { "_Hue", "_Saturation", "_Value" };

        // Index 0 = 1 étoile (niveau 2), index 1 = 2 étoiles (niveau 3). Réglage « sombre » choisi par l'utilisateur.
        // Les tailles 1,1 et 1,2 sont multipliées par l'échelle de base de l'hôte : LevelEffects la remplace sinon.
        const float OneStarScale = 1.1f, TwoStarScale = 1.2f;

        static List<LevelEffects.LevelSetup> Setups(float baseScale) => new List<LevelEffects.LevelSetup>
        {
            new LevelEffects.LevelSetup { m_scale = baseScale * OneStarScale, m_hue = 0f, m_saturation = 0.05f, m_value = -0.12f },
            new LevelEffects.LevelSetup { m_scale = baseScale * TwoStarScale, m_hue = -0.03f, m_saturation = 0.1f, m_value = -0.28f },
        };

        internal static void Apply()
        {
            LogReference("Wolf");
            var lox = PrefabManager.Instance.GetPrefab("Lox");
            if (!lox)
            {
                Plugin.Log.LogWarning("Lox : prefab introuvable, pas de teinte");
                return;
            }
            if (lox.GetComponentInChildren<LevelEffects>(true))
            {
                Plugin.Log.LogInfo("Lox : a déjà un LevelEffects, rien à ajouter");
                return;
            }
            var main = lox.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .OrderByDescending(r => r.sharedMesh ? r.sharedMesh.vertexCount : 0)
                .FirstOrDefault();
            if (!main)
            {
                Plugin.Log.LogWarning("Lox : aucun SkinnedMeshRenderer, pas de teinte");
                return;
            }
            var host = VisualRoot(lox.transform, main.transform);
            var effects = host.gameObject.AddComponent<LevelEffects>();
            effects.m_mainRender = main;
            var scale = host.localScale;
            bool uniform = Mathf.Approximately(scale.x, scale.y) && Mathf.Approximately(scale.x, scale.z);
            float baseScale = scale.x;
            if (!uniform)
                Plugin.Log.LogWarning($"Lox : échelle de base de {PathOf(lox.transform, host)} non uniforme ({scale.x:0.###}, {scale.y:0.###}, {scale.z:0.###}) : les lox étoilés perdront cette échelle");
            effects.m_levelSetups = Setups(uniform ? baseScale : 1f);
            Plugin.Log.LogInfo($"Lox : LevelEffects sur {PathOf(lox.transform, host)}, rendu {PathOf(lox.transform, main.transform)}, échelle de base {baseScale:0.###}");
            LogMaterial(main);
        }

        static void LogMaterial(Renderer renderer)
        {
            var material = renderer.sharedMaterials.FirstOrDefault();
            if (!material)
            {
                Plugin.Log.LogWarning("Lox : pas de matériau, seule la taille changera");
                return;
            }
            var missing = ColorProperties.Where(p => !material.HasProperty(p)).ToList();
            if (missing.Count == 0)
                Plugin.Log.LogInfo($"Lox : matériau {material.name} (shader {material.shader.name}), teinte possible");
            else
                Plugin.Log.LogWarning($"Lox : matériau {material.name} (shader {material.shader.name}) sans {string.Join(", ", missing)}, seule la taille changera");
        }

        // Pour comparer : où le jeu a mis le LevelEffects du loup. Les deux chemins doivent avoir la même forme.
        static void LogReference(string creature)
        {
            var prefab = PrefabManager.Instance.GetPrefab(creature);
            var effects = prefab ? prefab.GetComponentInChildren<LevelEffects>(true) : null;
            if (!effects) return;
            string render = effects.m_mainRender ? PathOf(prefab.transform, effects.m_mainRender.transform) : "aucun";
            Plugin.Log.LogInfo($"{creature} (référence) : LevelEffects sur {PathOf(prefab.transform, effects.transform)}, rendu {render}");
        }

        static Transform VisualRoot(Transform root, Transform t)
        {
            while (t.parent && t.parent != root) t = t.parent;
            return t;
        }

        static string PathOf(Transform root, Transform t)
        {
            var names = new List<string>();
            for (; t && t != root; t = t.parent) names.Insert(0, t.name);
            return names.Count == 0 ? "(racine)" : string.Join("/", names);
        }
    }
}
