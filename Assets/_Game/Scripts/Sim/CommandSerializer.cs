using System;
using System.IO;
using System.Numerics;

namespace RTS.Sim
{
    public static class CommandSerializer
    {
        const byte SpawnSquad = 1;
        const byte MoveSquad = 2;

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
                    break;
                case MoveSquadCommand move:
                    writer.Write(MoveSquad);
                    writer.Write(move.Player.Value);
                    writer.Write(move.Squad.Value);
                    Write(writer, move.Destination);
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
                    return new SpawnSquadCommand(player, ReadVector(reader), ReadVector(reader), reader.ReadInt32());
                case MoveSquad:
                    return new MoveSquadCommand(player, new SquadId(reader.ReadInt32()), ReadVector(reader));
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
