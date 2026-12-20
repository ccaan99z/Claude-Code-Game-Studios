using AirRTS.Buildings;
using AirRTS.Core;
using AirRTS.Data;
using AirRTS.InputControl;
using AirRTS.Orders;
using AirRTS.UI;
using AirRTS.Units;
using UnityEngine;

namespace AirRTS.Audio
{
    public sealed class GameAudio : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Clips
        {
            public AudioClip fire_cannon, fire_mg, fire_aa, missile_launch;
            public AudioClip explosion_small, explosion_large, ui_click, ui_confirm, ui_error;

            public bool Complete => fire_cannon && fire_mg && fire_aa && missile_launch &&
                explosion_small && explosion_large && ui_click && ui_confirm && ui_error;
        }

        [SerializeField] GameSession _session;
        [SerializeField] SelectionController _selection;
        [SerializeField] GameHud _hud;
        [SerializeField] Clips _clips;
        readonly AudioSource[] _world = new AudioSource[12];
        AudioSource _ui;
        Simulation _sim;
        int _next;
        public int PlayedCount { get; private set; }
        public bool HasAllClips => _clips != null && _clips.Complete;

        public void Configure(GameSession session, SelectionController selection, GameHud hud, Clips clips)
        {
            _session = session;
            _selection = selection;
            _hud = hud;
            _clips = clips;
        }

        void Awake()
        {
            _ui = gameObject.AddComponent<AudioSource>();
            _ui.playOnAwake = false;
            _ui.spatialBlend = 0;
            for (int i = 0; i < _world.Length; i++)
            {
                var source = new GameObject("World sound").AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.dopplerLevel = 0;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 60;
                source.maxDistance = 2500;
                _world[i] = source;
            }
        }

        void OnEnable()
        {
            if (!_session || _session.Sim == null || !_selection || !_hud || _clips == null) return;
            _sim = _session.Sim;
            _sim.Fired += Fired;
            _sim.UnitRemoved += UnitRemoved;
            _sim.BuildingRemoved += BuildingRemoved;
            _selection.CommandIssued += CommandIssued;
            _hud.ButtonPressed += Click;
        }

        void OnDisable()
        {
            if (_sim == null) return;
            _sim.Fired -= Fired;
            _sim.UnitRemoved -= UnitRemoved;
            _sim.BuildingRemoved -= BuildingRemoved;
            _selection.CommandIssued -= CommandIssued;
            _hud.ButtonPressed -= Click;
            _sim = null;
        }

        void Click() => PlayUI(_clips.ui_click);
        void CommandIssued(CommandResult result) => PlayUI(result.Ok ? _clips.ui_confirm : _clips.ui_error);

        void PlayUI(AudioClip clip)
        {
            if (clip) _ui.PlayOneShot(clip, 0.45f);
        }

        void Fired(UnitId attacker, UnitId target)
        {
            int viewer = _session.ViewerFaction;
            if (!_session.RevealAll && !_sim.IsVisible(viewer, attacker) && !_sim.IsVisible(viewer, target)) return;
            var unit = _sim.Get(attacker);
            if (unit == null)
            {
                var building = _sim.GetBuilding(attacker);
                if (building != null) PlayWorld(_clips.fire_aa, building.Position);
                return;
            }
            var clip = unit.Def.id switch
            {
                "ground_tank" => _clips.fire_cannon,
                "ground_aa" => _clips.fire_aa,
                _ => unit.Def.movementKind == MovementKind.FixedWing ? _clips.missile_launch : _clips.fire_mg
            };
            PlayWorld(clip, unit.Position);
        }

        void UnitRemoved(UnitState unit)
        {
            if (_session.RevealAll || _sim.WasVisibleOnRemoval(_session.ViewerFaction, unit.Id, unit.Faction))
                PlayWorld(unit.Def.id == "ground_tank" ? _clips.explosion_large : _clips.explosion_small, unit.Position);
        }

        void BuildingRemoved(BuildingState building)
        {
            if (_session.RevealAll || _sim.WasVisibleOnRemoval(_session.ViewerFaction, building.Id, building.Faction))
                PlayWorld(_clips.explosion_large, building.Position);
        }

        void PlayWorld(AudioClip clip, Vector3 position)
        {
            if (!clip) return;
            var source = _world[_next];
            _next = (_next + 1) % _world.Length;
            source.Stop();
            source.transform.position = position;
            source.PlayOneShot(clip, 0.7f);
            PlayedCount++;
        }
    }
}
