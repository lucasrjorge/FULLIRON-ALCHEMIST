using UnityEngine;

namespace Fulliron.Alchemy
{
    public static class StationVfx
    {
        static Material particleMaterial;
        static Material debrisMaterial;
        static Texture2D softDot;

        static void EnsureMaterial()
        {
            if (softDot == null)
            {
                const int size = 32;
                softDot = new Texture2D(size, size, TextureFormat.RGBA32, false);
                softDot.wrapMode = TextureWrapMode.Clamp;
                softDot.filterMode = FilterMode.Bilinear;
                var pixels = new Color[size * size];
                var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / (size * 0.5f);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
                softDot.SetPixels(pixels);
                softDot.Apply();
                softDot.hideFlags = HideFlags.HideAndDontSave;
            }

            if (particleMaterial != null)
                return;

            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            particleMaterial = new Material(shader);
            particleMaterial.mainTexture = softDot;
            if (particleMaterial.HasProperty("_Color"))
                particleMaterial.SetColor("_Color", Color.white);
            particleMaterial.hideFlags = HideFlags.HideAndDontSave;
        }

        static ParticleSystem CreateSystem(string name, Transform parent, Vector3 position, bool loop)
        {
            EnsureMaterial();
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = position;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = loop;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 240;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.09f);
            main.startColor = Color.white;
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.015f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.0f, 0f), new GradientAlphaKey(0.75f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.35f, 1f), new Keyframe(1f, 1.4f)));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = particleMaterial;
            renderer.sortingFudge = 0.4f;

            return ps;
        }

        public static ParticleSystem Fire(Transform parent, Vector3 position)
        {
            var ps = CreateSystem("VFX_FogoComponente", parent, position, true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(1f, 0.42f, 0.08f, 0.95f),
                new Color(1f, 0.82f, 0.3f, 0.9f));
            main.gravityModifier = -0.35f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 22f;
            shape.radius = 0.035f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.78f, 0.25f), 0f),
                    new GradientColorKey(new Color(1f, 0.3f, 0.05f), 0.55f),
                    new GradientColorKey(new Color(0.25f, 0.08f, 0.04f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0.55f, 0.6f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            var light = ps.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.range = 0.6f;
            light.intensity = 0.6f;
            light.color = new Color(1f, 0.5f, 0.16f);
            light.shadows = LightShadows.None;

            ps.Play();
            return ps;
        }

        public static void DebrisBurst(Vector3 origin, Vector3 surfacePoint, Color color,
            int count = 4, float scale = 1f, float linger = 6f)
        {
            EnsureDebrisMaterial();
            if (debrisMaterial == null)
                return;

            Color shardColor = color;
            int pieces = Mathf.Clamp(count, 1, 12);
            for (int i = 0; i < pieces; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shard.name = "VFX_Fragmento";
                var collider = shard.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.enabled = false;
                    Object.Destroy(collider);
                }

                float size = Random.Range(0.012f, 0.038f) * Mathf.Max(0.5f, scale);
                shard.transform.localScale = new Vector3(
                    size,
                    size * Random.Range(0.6f, 1.5f),
                    size * Random.Range(0.5f, 1.2f));
                shard.transform.rotation = Random.rotation;

                var renderer = shard.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = debrisMaterial;
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", shardColor);
                block.SetColor("_Color", shardColor);
                block.SetColor("_EmissionColor", shardColor * 1.8f);
                renderer.SetPropertyBlock(block);

                float angle = Random.value * Mathf.PI * 2f;
                float radius = Random.Range(0.05f, 0.2f) * Mathf.Max(0.6f, scale);
                var rest = surfacePoint
                           + new Vector3(Mathf.Cos(angle) * radius, size * 0.55f + Random.Range(0f, 0.02f),
                               Mathf.Sin(angle) * radius);
                var start = origin + Random.insideUnitSphere * 0.025f;
                var debris = shard.AddComponent<VfxDebris>();
                debris.Configure(start, rest,
                    Random.Range(0.06f, 0.2f) * Mathf.Max(0.6f, scale),
                    Random.Range(0.45f, 0.8f),
                    linger + Random.Range(0f, 2f),
                    Random.Range(120f, 420f));
            }
        }

        static void EnsureDebrisMaterial()
        {
            if (debrisMaterial != null)
                return;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                Debug.LogWarning("[Fulliron] Shader de fragmentos não encontrado.");
                return;
            }

            debrisMaterial = new Material(shader);
            debrisMaterial.SetColor("_BaseColor", Color.white);
            debrisMaterial.SetColor("_Color", Color.white);
            debrisMaterial.EnableKeyword("_EMISSION");
            debrisMaterial.SetColor("_EmissionColor", Color.black);
            debrisMaterial.hideFlags = HideFlags.HideAndDontSave;
        }

        public static ParticleSystem Smoke(Transform parent, Vector3 position, Color color)
        {
            var ps = CreateSystem("VFX_Fumaca", parent, position, true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(color.r, color.g, color.b, 0.55f));
            ps.Play();
            return ps;
        }

        public static ParticleSystem Flow(Transform parent, Vector3 position, Color color)
        {
            var ps = CreateSystem("VFX_Gas", parent, position, true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.35f, 0.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(color);
            ps.Play();
            return ps;
        }

        public static ParticleSystem Water(Transform parent, Vector3 position)
        {
            var ps = CreateSystem("VFX_Agua", parent, position, true);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.025f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.16f, 0.45f, 0.85f, 0.85f));
            main.gravityModifier = 1.2f;
            var shape = ps.shape;
            shape.rotation = new Vector3(180f, 0f, 0f);
            ps.Play();
            return ps;
        }

        public static void Burst(Vector3 position, Color color, float scale = 1f)
        {
            EnsureMaterial();
            var go = new GameObject("VFX_Estouro");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.duration = 0.35f;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f * scale, 0.07f * scale);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(color, Color.white, 0.45f));
            main.gravityModifier = 0.8f;
            main.maxParticles = 80;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 30) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.03f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = particleMaterial;

            ps.Play();
            Object.Destroy(go, 3f);
        }

        public static void Sparkle(Vector3 position, Color color)
        {
            Burst(position, Color.Lerp(color, Color.white, 0.5f), 0.65f);
        }

        public static GameObject Orb(Transform parent, Vector3 position, Color color, float size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "VFX_Componente";
            var collider = go.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);
            go.transform.SetParent(parent, true);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * size;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                var material = new Material(shader);
                material.SetColor("_BaseColor", color);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 2.2f);
                material.SetFloat("_Smoothness", 0.7f);
                material.hideFlags = HideFlags.HideAndDontSave;
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            return go;
        }
    }
}
