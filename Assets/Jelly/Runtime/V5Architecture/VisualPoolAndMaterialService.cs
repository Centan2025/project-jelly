using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace Jelly.V5
{
    /// <summary>
    /// V4.5 içindeki 40 GameObject.CreatePrimitive ve 15 çalışma zamanı new Material çağrısını
    /// URP SRP Batcher uyumlu ObjectPool + MaterialPropertyBlock yapısına dönüştürür.
    /// </summary>
    public sealed class VisualPoolAndMaterialService
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private readonly Dictionary<string, ObjectPool<GameObject>> _pools = new();
        private readonly MaterialPropertyBlock _mpb = new();
        private readonly Transform _poolRoot;

        public VisualPoolAndMaterialService(Transform poolRoot)
        {
            _poolRoot = poolRoot;
        }

        public void RegisterPrefab(string key, GameObject prefab, int defaultCapacity = 12, int maxSize = 64)
        {
            if (_pools.ContainsKey(key) || prefab == null) return;

            _pools[key] = new ObjectPool<GameObject>(
                createFunc: () =>
                {
                    var go = Object.Instantiate(prefab, _poolRoot);
                    go.SetActive(false);
                    return go;
                },
                actionOnGet: go => go.SetActive(true),
                actionOnRelease: go =>
                {
                    go.SetActive(false);
                    go.transform.SetParent(_poolRoot, false);
                },
                actionOnDestroy: Object.Destroy,
                collectionCheck: false,
                defaultCapacity: defaultCapacity,
                maxSize: maxSize
            );
        }

        public GameObject Spawn(string key, Vector3 position, Quaternion rotation)
        {
            if (!_pools.TryGetValue(key, out var pool)) return null;
            var go = pool.Get();
            go.transform.SetPositionAndRotation(position, rotation);
            return go;
        }

        public void Despawn(string key, GameObject instance)
        {
            if (instance == null) return;
            if (_pools.TryGetValue(key, out var pool))
                pool.Release(instance);
            else
                Object.Destroy(instance);
        }

        /// <summary>
        /// Yeni Material örneği oluşturmadan (0 GC, 0 batch kırılması) renk ve emisyon uygular.
        /// </summary>
        public void ApplyThemeTint(Renderer targetRenderer, Color baseColor, Color emissionColor)
        {
            if (targetRenderer == null) return;
            targetRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, baseColor);
            _mpb.SetColor(EmissionColorId, emissionColor);
            targetRenderer.SetPropertyBlock(_mpb);
        }
    }
}
