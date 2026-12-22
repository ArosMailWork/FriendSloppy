# VFX (`Assets/FriendSloppy/VFX/Runtime`)

Asmdef `FriendSloppy.VFX`, namespace `FriendSloppy.VFX`. References only `Mirror` and `UniTask`. No Odin, no FriendSloppy.Core.

## Files
| File | Role |
|---|---|
| `Outline` | Mesh outline (mask + fill materials from `Resources/Materials/OutlineMask|OutlineFill`). |
| `Pool` | Plain class: one prefab's stack of inactive instances. Honors `despawnTime`. |
| `PoolManager` | Self-installing singleton: `Spawn`, `TakeFromPool`, `Despawn`, `Preload`, `GetPoolCount`. |
| `GameUnit` | Marker added to each pooled **instance** (never the prefab): `Pool` link + version for cancelling stale delayed despawns. |
| `ParticleLibSO` | ScriptableObject: `name -> prefab (+ lifetime)`; network id = FNV-1a hash of the name (`ParticleLibSO.GetId`). |
| `ParticleManager` | Scene singleton owning the library; `SpawnParticle(name or id, pos, forward, parent, despawnDelay)`. |
| `ParticlePlayer` | UnityEvent/inspector helper: `Play(Transform)`. |
| `NetworkVfx` | Server -> all clients pooled particle spawn. |

## Setup
1. Create a `ParticleLibSO` (Create > FriendSloppy > VFX > Particle Library); set `lifetime` per entry (0 = manual despawn).
2. First scene: GameObject with `ParticleManager` (assign library). `PoolManager` is created automatically on first use.
3. Online scene: GameObject with `NetworkIdentity` + `NetworkVfx` (scene object, one per scene).
4. Outline: shipped in `VFX/Runtime/Resources/` (shaders `FriendSloppy/OutlineMask|OutlineFill`, URP); materials at `Resources/Materials/OutlineMask` and `.../OutlineFill` (paths unchanged).

## Usage
```csharp
// Server: every client (incl. host) spawns the pooled particle facing the normal
NetworkVfx.Instance.Play("hit_spark", hit.point, hit.normal);
// Local only
ParticleManager.Instance.SpawnParticle("dust", pos, Vector3.up);
// Plain pooling
var go = PoolManager.Instance.Spawn(prefab, pos, rot, despawnTime: 2f);   // <=0 => call Despawn yourself
PoolManager.Instance.Despawn(go);
```

## Fixes vs SkyMail
- `Pool` is a plain class; `despawnTime` is honored (UniTask delay, cancelled if despawned/respawned early).
- Prefab assets are never mutated; `GameUnit` goes on the instance. The unused `GameUnit.transform` field was removed (it hid `Component.transform`).
- `PoolEffect` replaced by `SpawnParticle` with auto-despawn from the library lifetime. `Spawner/TestObj` not ported.
- Outline (risk #12): meshes are no longer modified in place. An outline-ready copy (smooth normals in UV3, extra submesh) is created once per source mesh, cached in a static dictionary, and assigned to the renderer's `sharedMesh`; the asset is untouched. The copies live until domain reload / play-mode exit (cache is cleared at startup). Mesh Read/Write must still be enabled for outlined meshes (as before).
