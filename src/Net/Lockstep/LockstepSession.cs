using T1InvRec.Net.Diagnostics;
using T1InvRec.Net.Protocol;
using T1InvRec.Net.Serialization;
using T1InvRec.Sim.Commands;
using T1InvRec.Sim.Core;

namespace T1InvRec.Net.Lockstep;

/*
 * File: src/Net/Lockstep/LockstepSession.cs
 *
 * Local orders are delayed; a tick runs only when every human player's batch is present.
 * Checksums every N ticks; mismatch sets Desynced and stops advancement.
 */

/// <summary>Coordinates deterministic lockstep tick advancement.</summary>
public sealed class LockstepSession {
    private readonly CommandDelayBuffer _buffer = new();
    private readonly CommandBatcher _batcher = new();
    private readonly List<byte[]> _outgoing = [];
    private readonly Dictionary<int, int> _remoteHash = [];
    private readonly Dictionary<int, int> _localHash = [];
    private readonly int[] _humanPlayers;

    public LockstepSession(int localPlayerId, int[] humanPlayerIds, int delayTicks, bool checksumPeers) {
        LocalPlayerId = localPlayerId;
        _humanPlayers = humanPlayerIds.Length == 0 ? [localPlayerId] : humanPlayerIds;
        Delay = new InputDelayCalculator(delayTicks);
        ChecksumPeers = checksumPeers;
        foreach (var player in _humanPlayers) {
            for (var t = 0; t < Delay.DelayTicks; t++) {
                _buffer.Store(t, player, []);
            }
        }
    }

    public int LocalPlayerId { get; }
    public InputDelayCalculator Delay { get; }
    public bool ChecksumPeers { get; }
    public bool Desynced { get; private set; }
    public DesyncReport? LastDesync { get; private set; }
    public HandshakeMessage? Handshake { get; set; }

    public static LockstepSession LocalOffline(int delayTicks = 0) {
        return new LockstepSession(0, [0], delayTicks, checksumPeers: false);
    }

    public void SubmitLocal(GameCommand command) {
        var delayed = command with {
            PlayerId = LocalPlayerId,
            TargetTick = command.TargetTick
        };
        _batcher.Add(delayed);
    }

    public void BeginFrame(int simTick) {
        var target = simTick + Delay.DelayTicks;
        var drained = _batcher.Drain();
        var stamped = new List<GameCommand>(drained.Count);
        foreach (var command in drained) {
            stamped.Add(command with { TargetTick = target, PlayerId = LocalPlayerId });
        }

        _buffer.Store(target, LocalPlayerId, stamped);
        _outgoing.Add(LockstepWire.CommandsPacket(new GameCommandPacket {
            Tick = target,
            PlayerId = LocalPlayerId,
            Commands = stamped
        }));
    }

    public void Receive(byte[] packet) {
        if (!LockstepWire.TryRead(packet, out _, out var commands, out var checksum, out var handshake)) {
            return;
        }

        if (handshake is not null) {
            Handshake = handshake;
            return;
        }

        if (commands is not null) {
            _buffer.Store(commands.Tick, commands.PlayerId, commands.Commands);
        }

        if (checksum is not null) {
            _remoteHash[checksum.Tick] = checksum.Hash;
            CompareChecksum(checksum.Tick);
        }
    }

    public bool TryAdvance(int simTick, out IReadOnlyList<GameCommand> commands) {
        commands = [];
        if (Desynced) {
            return false;
        }

        foreach (var player in _humanPlayers) {
            if (!_buffer.Has(simTick, player)) {
                return false;
            }
        }

        var merged = new List<GameCommand>();
        foreach (var player in _humanPlayers) {
            if (_buffer.TryTake(simTick, player, out var batch)) {
                merged.AddRange(batch);
            }
        }

        commands = merged;
        return true;
    }

    public void OnTickCompleted(int simTick, StateChecksum checksum) {
        if (!ChecksumPeers) {
            return;
        }

        _outgoing.Add(LockstepWire.ChecksumPacket(new ChecksumPacket {
            Tick = simTick,
            PlayerId = LocalPlayerId,
            Hash = checksum.Hash
        }));
        _localHash[simTick] = checksum.Hash;
        CompareChecksum(simTick);
    }

    public IReadOnlyList<byte[]> DrainOutgoing() {
        var copy = _outgoing.ToArray();
        _outgoing.Clear();
        return copy;
    }

    public void QueueHandshake(HandshakeMessage message) {
        Handshake = message;
        _outgoing.Add(LockstepWire.HandshakePacket(message));
    }

    private void CompareChecksum(int tick) {
        if (!_localHash.TryGetValue(tick, out var local) || !_remoteHash.TryGetValue(tick, out var remote)) {
            return;
        }

        if (local == remote) {
            return;
        }

        Desynced = true;
        LastDesync = new DesyncReport {
            Tick = tick,
            LocalHash = local,
            RemoteHash = remote,
            LocalPlayerId = LocalPlayerId
        };
    }
}
