using System.Globalization;
using GameKit.Core;
using GameKit.Runtime;
using Shooter.Core;
using Shooter.Protocol;
using Shooter.Runtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shooter.NetV2
{
    public sealed partial class NetV2Client
    {
        // サーバーのマップは Id で届くので、シーンの表で引いたパスと今のシーンのパスを比べる。シーンの名前やファイル名では比べない。
        private void LoadMap(string map)
        {
            _mapChange.Enter(map);
            _loadingMap = map;
            _mapTransition = null;
            _mapPending = false;
            var scene = Scenes.Find(map);
            if (scene == null)
            {
                Leave(ExitMisconfigured, LogTag + " the server's map " + map + " is not an id in the scene table ("
                    + string.Join(", ", SceneTable.Ids(Scenes.Table)) + "); add the map to the table and rebuild");
                return;
            }

            if (Scenes.IsActive(map))
            {
                EnterMap(map);
                return;
            }

            if (!Scenes.InBuild(scene.ScenePath))
            {
                Leave(ExitMisconfigured, LogTag + " the server's map " + map + " (" + scene.ScenePath + ") is not a scene in this build; build the map and rebuild");
                return;
            }

            Debug.Log(LogTag + " loading the server's map " + map + " (" + scene.ScenePath + ")", this);
            _mapPending = true;
            StepMapLoad();
        }

        // 切り替えは暗転してから読み込むので、読み終えてシーンが有効になった (明転に入った) ところで地図を作る。
        // メニューからの切り替えがまだ明転している間は新しく始められないので、終わるのを待ってから始める。
        private void StepMapLoad()
        {
            if (!_mapPending)
            {
                return;
            }

            if (_mapTransition == null)
            {
                if (Scenes.IsSwitching)
                {
                    return;
                }

                _mapTransition = Scenes.Go(_loadingMap, this);
                if (_mapTransition == null)
                {
                    _mapPending = false;
                    Leave(ExitMisconfigured, LogTag + " cannot switch to the server's map " + _loadingMap);
                }

                return;
            }

            switch (_mapTransition.Stage)
            {
                case SceneTransitionStage.Failed:
                    var failure = _mapTransition.Failure;
                    _mapTransition = null;
                    _mapPending = false;
                    Leave(ExitMisconfigured, LogTag + " cannot load the server's map " + _loadingMap + " (" + failure + ")");
                    break;
                case SceneTransitionStage.FadingIn:
                case SceneTransitionStage.Finished:
                    _mapTransition = null;
                    _mapPending = false;
                    EnterMap(_loadingMap);
                    break;
            }
        }

        // サーバーは同じ接続のまま次の試合を新しいマップで始めるので、つなぎ直さずに、マップから作った物だけを捨てて新しいシーンで作り直す。
        private void ChangeMap(string map)
        {
            Debug.Log(MapVoteLog.ClientMapChanging(_mapChange.CurrentMap, map), this);
            LeaveMap();
            LoadMap(map);
        }

        // Destroy はフレームの終わりまで遅れ、その間も Unity の == null は偽のままなので、捨てた物を指す欄は自分で空にする。
        private void LeaveMap()
        {
            if (_match != null)
            {
                _match.PlayerAdded -= AddRemote;
                _match.PlayerRemoved -= RemoveRemote;
                _match.Reconciled -= HandleReconciled;
                _match.LadderGrabbed -= HandleLadderGrabbed;
                _match.Detach();
                _match = null;
            }

            _heldContinuous = null;
            _heldContinuousWeaponId = null;
            _offhandTrigger.Forget();
            _akimboReloads.Forget();
            _viewmodel = null;
            _wasReloading = false;
            _loadout.Bind(null);
            DestroyViews();
            foreach (var part in _parts)
            {
                (part as INetV2MapPart)?.LeaveMap();
            }

            _local = null;
            _presentation = null;
            _dryFire = null;
            _lockOn = null;
            _pingDisplay = null;
            _hud = null;
            _remoteRoot = null;
            _world = null;
            _structures?.ClearStates();
        }

        private System.Numerics.Vector3? ControlPointPosition(int index)
        {
            foreach (var zone in _zones)
            {
                if (zone != null && zone.Index == index)
                {
                    return zone.transform.position.ToNumerics();
                }
            }

            return null;
        }

        private void EnterMap(string map)
        {
            if (!ClientWorld.TryLoad(MapCollisionFiles.Directory, map, out _world, out var error))
            {
                Leave(ExitMisconfigured, LogTag + " " + error);
                return;
            }

            Debug.Log(_world.LogLine, this);
            var motor = _client.Motor;
            Debug.Log(LogTag + " motor from the server's rules walk=" + motor.Motor.WalkSpeed.ToString(CultureInfo.InvariantCulture)
                + " sprint=" + motor.Motor.SprintSpeed.ToString(CultureInfo.InvariantCulture)
                + " height=" + motor.Stance.Standing.Height.ToString(CultureInfo.InvariantCulture)
                + " radius=" + motor.Stance.Radius.ToString(CultureInfo.InvariantCulture)
                + " proneSpeed=" + motor.Prone.Speed.ToString(CultureInfo.InvariantCulture), this);
            _match = new ClientMatch(_client, _world.CreateSimulation(motor, _client.TickRate, _client.KillPlaneY, _client.Knockback));
            _match.HeldWeaponSource = () => _weapons.SpecFor(ClientFire.CurrentWeaponId(CurrentOwner()));
            _weaponHooks.Projectiles.Attach(
                new NetV2Projectiles(_weapons), _world.Collision, Physics.DefaultRaycastLayers, Physics.gravity.ToNumerics(), _client.PlayerId);
            _weaponHooks.Beams.Attach(_world.Collision, Physics.DefaultRaycastLayers, _client.PlayerId);
            _weaponHooks.Spray.Attach(_world.Collision, Physics.DefaultRaycastLayers, _client.PlayerId);
            _match.PlayerAdded += AddRemote;
            _match.PlayerRemoved += RemoveRemote;
            _match.Reconciled += HandleReconciled;
            _match.LadderGrabbed += HandleLadderGrabbed;
            var scene = SceneManager.GetActiveScene();
            _structures.Enter(scene, _world);
            _vehicles.Enter(scene, _match.Vehicles, _client.Motor.Stance, _weapons);
            CollectControlPoints(scene);
            _remoteRoot = new GameObject("NetV2Players").transform;
            foreach (var id in _match.RemotePlayerIds)
            {
                AddRemote(id);
            }

            // 見通しは照準の吸い付き (AttachAimAssist) と同じく地図の当たりと煙で確かめ、名前が見える相手と吸い付く相手を揃える。
            _nameplates = new ClientNameplateContacts(
                _client.PlayerId,
                () => _client.LatestSnapshot,
                _match.TrySampleRemote,
                _world.Collision,
                _client.Motor.Stance,
                (eye, point) => EnemySenses.IsVisionBlocked(eye.ToUnity(), point.ToUnity()));
            GameSignals.Nameplates.Publish(_nameplates);

            _hud = NetV2Hud.Create(_client.PlayerId, _client.MaxHealth, _weapons.OwnSpecFor, _client.TickRate, _names, _client.KillConfirmed);
            _hud.BindStatusEffects(_weaponHooks.StatusEffects);
            _hud.BindInventory(_inventory);

            _loadout.Bind(GameUi.LoadoutSelect);

            if (_client.LatestSnapshot != null)
            {
                HandleSnapshot(_client.LatestSnapshot);
            }

            Debug.Log(LogTag + " synchronized with the server; map " + map, this);
        }

        private void CollectControlPoints(Scene scene)
        {
            _zones.Clear();
            foreach (var root in scene.GetRootGameObjects())
            {
                _zones.AddRange(root.GetComponentsInChildren<ControlPointZone>(false));
            }
        }

        // 拠点の円盤を持ち主の色で塗る。拠点はマップの番号 (ControlPointZone.Index) で指す
        private void ShowControlPoints(SnapshotMessage snapshot)
        {
            var points = snapshot.ControlPoints;
            foreach (var zone in _zones)
            {
                if (zone == null)
                {
                    continue;
                }

                var at = points.IndexOf(zone.Index);
                Team? owner = at >= 0 && points[at].HasOwner ? points[at].Owner : (Team?)null;
                if (zone.Owner != owner)
                {
                    zone.ShowOwner(owner);
                }
            }
        }
    }
}
