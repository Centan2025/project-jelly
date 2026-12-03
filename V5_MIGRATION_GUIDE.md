# Project Jelly V4.5 -> V5.0 Modüler Geçiş Rehberi

Bu paket, `EndlessTrackManager.cs` (4.886 satır) monolitini sorumluluklarına göre 6 temiz C# sınıfına ayırır:

1. `TrackGeometryService.cs` — 5.0m parkur koordinatları, viraj teğeti ve V4.5 rampa yüksekliği (`+3.8m` / `+7.6m`).
2. `RunnerMotionController.cs` — Kinematik hareket, bölünme yumuşatması ve V4.5 darbe hız toparlanması (`%70-%100`).
3. `ObstacleCollisionSolver.cs` — Perfect Fit / Clean Pass toleransları, tek tetikli rampa ve kırılmış üst kat cam kuralı.
4. `CameraRigController.cs` — V4.2/V4.3 kompozisyon kilitli kamera (`29°` pitch, `0°` roll, `6.45m–8.10m`, `54°–62°` FOV).
5. `VisualPoolAndMaterialService.cs` — 40 `CreatePrimitive` yerine `ObjectPool<GameObject>`, 15 `new Material` yerine `MaterialPropertyBlock`.
6. `EndlessTrackOrchestrator.cs` — Sahnedeki tek giriş noktası (Unity Profiler işaretçili).

## Unity 6 İçine Aktarım Adımları
1. `Scripts/V5Architecture/` klasörünü `Assets/Jelly/Runtime/V5Architecture/` altına kopyala.
2. Mevcut `EndlessTrackManager.cs` içindeki segment üretimi ve HUD event çağrılarını kademeli olarak `EndlessTrackOrchestrator` olaylarına bağla.
3. Trellis -> Blender'dan gelen FBX prefablarını `VisualPoolAndMaterialService.RegisterPrefab(...)` ile havuza kaydet ve eski `CreatePrimitive` çağrılarını sil.
4. Kullanılmayan `JellyUIManager.cs` ve `Phase3MobileHUDSystem.cs` dosyalarını projeden kaldır.
