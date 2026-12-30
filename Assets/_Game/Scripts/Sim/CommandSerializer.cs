using System;
using System.IO;
using System.Numerics;

namespace RTS.Sim
{
    public static class CommandSerializer
    {
        const byte SpawnSquad = 1;
        const byte MoveSquad = 2;
        const byte SetFormation = 3;
        const byte AttackSquad = 4;
        const byte SetStance = 5;

        public static byte[] Serialize(Command command)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            switch (command)
            {
                case SpawnSquadCommand spawn:
                    writer.Write(SpawnSquad);
                    writer.Write(spawn.Player.Value);
                    Write(writer, spawn.Position);
                    Write(writer, spawn.Facing);
                    writer.Write(spawn.Count);
                    writer.Write((byte)spawn.Type);
                    break;
                case MoveSquadCommand move:
                    writer.Write(MoveSquad);
                    writer.Write(move.Player.Value);
                    writer.Write(move.Squad.Value);
                    Write(writer, move.Destination);
                    writer.Write(move.Facing.HasValue);
                    if (move.Facing.HasValue) Write(writer, move.Facing.Value);
                    break;
                case SetFormationCommand set:
                    writer.Write(SetFormation);
                    writer.Write(set.Player.Value);
                    writer.Write(set.Squad.Value);
                    writer.Write((byte)set.Formation);
                    break;
                case AttackSquadCommand attack:
                    writer.Write(AttackSquad);
                    writer.Write(attack.Player.Value);
                    writer.Write(attack.Squad.Value);
                    writer.Write(attack.Target.Value);
                    break;
                case SetStanceCommand stance:
                    writer.Write(SetStance);
                    writer.Write(stance.Player.Value);
                    writer.Write(stance.Squad.Value);
                    writer.Write((byte)stance.Stance);
                    break;
                default:
                    throw new ArgumentException($"Unknown command {command.GetType().Name}");
            }
            writer.Flush();
            return stream.ToArray();
        }

        public static Command Deserialize(byte[] data)
        {
            using var reader = new BinaryReader(new MemoryStream(data));
            var type = reader.ReadByte();
            var player = new PlayerId(reader.ReadByte());
            switch (type)
            {
                case SpawnSquad:
                    return new SpawnSquadCommand(player, ReadVector(reader), ReadVector(reader), reader.ReadInt32(),
                        (UnitType)reader.ReadByte());
                case MoveSquad:
                    var squad = new SquadId(reader.ReadInt32());
                    var destination = ReadVector(reader);
                    var facing = reader.ReadBoolean() ? ReadVector(reader) : (Vector2?)null;
                    return new MoveSquadCommand(player, squad, destination, facing);
                case SetFormation:
                    return new SetFormationCommand(player, new SquadId(reader.ReadInt32()),
                        (FormationType)reader.ReadByte());
                case AttackSquad:
                    return new AttackSquadCommand(player, new SquadId(reader.ReadInt32()),
                        new SquadId(reader.ReadInt32()));
                case SetStance:
                    return new SetStanceCommand(player, new SquadId(reader.ReadInt32()), (Stance)reader.ReadByte());
                default:
                    throw new InvalidDataException($"Unknown command type {type}");
            }
        }

        static void Write(BinaryWriter writer, Vector2 value)
        {
            writer.Write(value.X);
            writer.Write(value.Y);
        }

        static Vector2 ReadVector(BinaryReader reader)
        {
            var x = reader.ReadSingle();
            var y = reader.ReadSingle();
            return new Vector2(x, y);
        }
    }
}
