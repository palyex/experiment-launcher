using System;
using System.Collections.Generic;
using System.IO;

namespace AIIndustry.Core
{
    /// <summary>
    /// Écrit et relit les demandes des joueurs. À la lecture, tout est suspect : un message mal formé
    /// lève InvalidDataException et son auteur est exclu.
    /// </summary>
    public static class CommandCodec
    {
        private const int MaxProducts = 64, MaxText = 64;

        private sealed class Entry
        {
            public Type Type;
            public Action<BinaryWriter, IGameCommand> Write;
            public Func<BinaryReader, IGameCommand> Read;
        }

        // Le rang dans cette liste est le numéro envoyé : toujours ajouter à la fin.
        private static readonly List<Entry> Entries = new List<Entry>();

        static CommandCodec()
        {
            Add((writer, command) =>
            {
                writer.Write((byte)Math.Min(MaxProducts, command.ProductIds.Length));
                for (int i = 0; i < command.ProductIds.Length && i < MaxProducts; i++) writer.Write(command.ProductIds[i]);
            }, reader =>
            {
                int count = reader.ReadByte();
                if (count > MaxProducts) throw new InvalidDataException("Trop de produits.");
                var products = new string[count];
                for (int i = 0; i < count; i++) products[i] = Text(reader);
                return new OrderCommand(products);
            });
            Add<PickUpParcelsCommand>((_, __) => { }, _ => new PickUpParcelsCommand());
            Add((writer, command) =>
            {
                writer.Write(command.Placement.X);
                writer.Write(command.Placement.Y);
                writer.Write(command.Placement.Z);
                writer.Write(command.Placement.Yaw);
            }, reader => new PlaceHeldCommand(new Placement(Number(reader), Number(reader), Number(reader), Number(reader))));
            Add((writer, command) => writer.Write(command.ItemId), reader => new OpenBoxCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.ItemId), reader => new TakeItemCommand(reader.ReadInt32()));
            Add<StoreHeldCommand>((_, __) => { }, _ => new StoreHeldCommand());
            Add((writer, command) => writer.Write(command.BoxId), reader => new TakeEmptyBoxCommand(reader.ReadInt32()));
            Add<ThrowBoxesCommand>((_, __) => { }, _ => new ThrowBoxesCommand());
            Add((writer, command) => writer.Write(command.ItemId), reader => new ReturnProductCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.ComputerId), reader => new InstallHeldCommand(reader.ReadInt32()));
            Add((writer, command) =>
            {
                writer.Write(command.ComputerId);
                writer.Write(command.Cord.HasValue);
                if (command.Cord.HasValue) writer.Write((int)command.Cord.Value);
            }, reader => new TakeCableEndCommand(reader.ReadInt32(), reader.ReadBoolean() ? Choice<ComponentCategory>(reader) : (ComponentCategory?)null));
            Add((writer, command) => Optional(writer, command.SocketId), reader => new PlugEndCommand(Optional(reader)));
            Add<DropCableEndCommand>((_, __) => { }, _ => new DropCableEndCommand());
            Add((writer, command) => writer.Write((int)command.Cord), reader => new PullOutCommand(Choice<ComponentCategory>(reader)));
            Add((writer, command) => writer.Write(command.ComputerId), reader => new LiftComputerCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.DeviceId), reader => new LiftDeviceCommand(Text(reader)));
            Add((writer, command) =>
            {
                writer.Write(command.ComputerId);
                writer.Write((int)command.Category);
            }, reader => new RemoveComponentCommand(reader.ReadInt32(), Choice<ComponentCategory>(reader)));
            Add((writer, command) => writer.Write(command.ComputerId), reader => new ConnectCableCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.ComputerId), reader => new ToggleComputerCommand(reader.ReadInt32()));
            Add((writer, command) =>
            {
                writer.Write((int)command.Job);
                writer.Write(command.Storey);
            }, reader => new CallElectricianCommand(Choice<ElectricianJob>(reader), reader.ReadInt32()));
            Add((writer, command) => writer.Write((int)command.Equipment), reader => new BuyEquipmentCommand(Choice<Equipment>(reader)));
            Add((writer, command) =>
            {
                writer.Write(command.Name);
                writer.Write((int)command.Kind);
            }, reader => new CreateModelCommand(Text(reader), Choice<AiKind>(reader)));
            Add((writer, command) => writer.Write(command.Name), reader => new RenameModelCommand(Text(reader)));
            Add((writer, command) => writer.Write((int)command.Data), reader => new TrainVersionCommand(Choice<AiData>(reader)));
            Add<CancelTrainingCommand>((_, __) => { }, _ => new CancelTrainingCommand());
            Add<TestVersionCommand>((_, __) => { }, _ => new TestVersionCommand());
            Add((writer, command) =>
            {
                writer.Write(command.SpaceOwner.Value);
                writer.Write(command.DeviceId);
            }, reader => new ToggleDeviceCommand(new PlayerId(reader.ReadUInt64()), Text(reader)));
            Add<MoveCommand>((_, __) => { }, _ => new MoveCommand());
            Add((writer, command) => writer.Write(command.ClientId), reader => new AcceptContractCommand(Text(reader)));
            Add<AbandonContractCommand>((_, __) => { }, _ => new AbandonContractCommand());
            Add((writer, command) => writer.Write(command.StyleId), reader => new BuyStyleCommand(Text(reader)));
            Add((writer, command) =>
            {
                writer.Write((int)command.Target);
                Optional(writer, command.StyleId);
            }, reader => new ApplyStyleCommand(Choice<StyleTarget>(reader), Optional(reader)));
            Add((writer, command) =>
            {
                writer.Write(command.Receiver.Value);
                writer.Write(command.Amount.Cents);
            }, reader => new GiveMoneyCommand(new PlayerId(reader.ReadUInt64()), Money.FromCents(reader.ReadInt64())));
            Add((writer, command) => writer.Write(command.VehicleId), reader => new BuyVehicleCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.VehicleId), reader => new CallVehicleCommand(Text(reader)));
            Add<StoreVehicleCommand>((_, __) => { }, _ => new StoreVehicleCommand());
            Add((writer, command) =>
            {
                writer.Write(command.VehicleId);
                writer.Write((int)command.Part);
            }, reader => new UpgradeVehicleCommand(Text(reader), Choice<VehiclePart>(reader)));
            Add((writer, command) =>
            {
                writer.Write(command.VehicleId);
                writer.Write(command.OptionId);
            }, reader => new CustomizeVehicleCommand(Text(reader), Text(reader)));
            Add((writer, command) => writer.Write(command.ItemId), reader => new WearCommand(Text(reader)));
            Add<OpenCrateCommand>((_, __) => { }, _ => new OpenCrateCommand());
            Add((writer, command) => writer.Write(command.Code), reader => new UseCodeCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.PetId), reader => new CallPetCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.ComputerId), reader => new LiftServerCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.Ride), reader => new RideForkliftCommand(reader.ReadBoolean()));
            Add<ChangeRegionCommand>((_, __) => { }, _ => new ChangeRegionCommand());
            Add((writer, command) => writer.Write(command.CustomerId), reader => new AcceptOrderCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.CustomerId), reader => new AbandonOrderCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.CustomerId), reader => new DeliverOrderCommand(Text(reader)));
            Add<LoadVehicleCommand>((_, __) => { }, _ => new LoadVehicleCommand());
            Add((writer, command) => writer.Write(command.ComputerId), reader => new UnloadComputerCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.ItemId), reader => new UnloadItemCommand(reader.ReadInt32()));
            Add((writer, command) =>
            {
                writer.Write(command.ComputerId);
                writer.Write((int)command.Asking);
            }, reader => new ListComputerCommand(reader.ReadInt32(), Choice<AskingPrice>(reader)));
            Add((writer, command) => writer.Write(command.ComputerId), reader => new WithdrawListingCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.OfferId), reader => new AcceptOfferCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.OfferId), reader => new DeclineOfferCommand(reader.ReadInt32()));
            Add((writer, command) => writer.Write(command.OfferId), reader => new NegotiateOfferCommand(reader.ReadInt32()));
            Add((writer, command) =>
            {
                writer.Write(command.ComputerId);
                writer.Write((int)command.Face);
                writer.Write((int)command.Tint);
            }, reader => new SetScreenCommand(reader.ReadInt32(), Choice<ScreenFace>(reader), Choice<ScreenTint>(reader)));
            Add((writer, command) => writer.Write(command.EmployeeId), reader => new HireCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.EmployeeId), reader => new DismissCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.CustomerId), reader => new EntrustOrderCommand(Text(reader)));
            Add((writer, command) => writer.Write(command.TakesOrders), reader => new SetWorkshopAutoCommand(reader.ReadBoolean()));
            Add((writer, command) =>
            {
                writer.Write(command.SpotId);
                writer.Write((int)command.Finish);
                writer.Write((int)command.Light);
                writer.Write((int)command.Back);
            }, reader => new OrderShowcaseCommand(Text(reader), Choice<ShowcaseFinish>(reader), Choice<ShowcaseLight>(reader), Choice<ShowcaseBack>(reader)));
            Add((writer, command) =>
            {
                writer.Write(command.SpotId);
                writer.Write((int)command.Finish);
                writer.Write((int)command.Light);
                writer.Write((int)command.Back);
            }, reader => new CustomizeShowcaseCommand(Text(reader), Choice<ShowcaseFinish>(reader), Choice<ShowcaseLight>(reader), Choice<ShowcaseBack>(reader)));
            Add((writer, command) =>
            {
                writer.Write(command.Owner.Value);
                writer.Write((byte)command.Seat);
            }, reader => new BoardVehicleCommand(new PlayerId(reader.ReadUInt64()), reader.ReadByte()));
            Add<LeaveVehicleCommand>((_, __) => { }, _ => new LeaveVehicleCommand());
            Add((writer, command) =>
            {
                writer.Write(command.Guest.Value);
                writer.Write((byte)command.Rights);
            }, reader => new SetAccessCommand(new PlayerId(reader.ReadUInt64()), (AccessRight)reader.ReadByte()));
            Add((writer, command) =>
            {
                writer.Write(command.Edition);
                writer.Write(command.Number);
            }, reader => new ReceiveEditionCommand(Text(reader), reader.ReadInt32()));
            Add<UnlockAdminCommand>((_, __) => { }, _ => new UnlockAdminCommand());
            Add((writer, command) =>
            {
                writer.Write(command.Owner.Value);
                byte[] action = Write(command.Action);
                writer.Write((ushort)action.Length);
                writer.Write(action);
            }, reader =>
            {
                var owner = new PlayerId(reader.ReadUInt64());
                IGameCommand action = Read(reader.ReadBytes(reader.ReadUInt16()));
                return ActForCommand.CanAsk(action) ? new ActForCommand(owner, action) : throw new InvalidDataException("Demande impossible pour un ami.");
            });
            Add<LetGoCommand>((_, __) => { }, _ => new LetGoCommand());
            Add((writer, command) =>
            {
                writer.Write((int)command.Look.Shape);
                writer.Write((int)command.Look.Eyes);
                writer.Write((int)command.Look.Tint);
                writer.Write((int)command.Look.Aura);
                writer.Write((int)command.Look.Mood);
            }, reader => new DressModelCommand(new AiLook(Choice<AiShape>(reader), Choice<AiEyes>(reader), Choice<AiTint>(reader), Choice<AiAura>(reader), Choice<AiMood>(reader))));
            Add((writer, command) =>
            {
                writer.Write(command.Owner.Value);
                writer.Write(command.Strength);
            }, reader => new JoltCargoCommand(new PlayerId(reader.ReadUInt64()), Number(reader)));
            Add((writer, command) => writer.Write(command.CustomerId), reader => new SetUpOrderCommand(Text(reader)));
            Add((writer, command) =>
            {
                writer.Write(command.CustomerId);
                writer.Write((int)command.Cable);
            }, reader => new ConnectOrderCommand(Text(reader), Choice<CustomerCable>(reader)));
        }

        /// <summary>Faux pour les outils de test, qui n'existent pas en multijoueur.</summary>
        public static bool CanWrite(IGameCommand command) => Entries.Exists(entry => entry.Type == command.GetType());

        public static byte[] Write(IGameCommand command)
        {
            int index = Entries.FindIndex(entry => entry.Type == command.GetType());
            if (index < 0) throw new ArgumentException($"{command.GetType().Name} ne peut pas être envoyée.");
            var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write((byte)index);
                Entries[index].Write(writer, command);
            }
            return stream.ToArray();
        }

        public static IGameCommand Read(byte[] data)
        {
            try
            {
                using var reader = new BinaryReader(new MemoryStream(data));
                int index = reader.ReadByte();
                if (index >= Entries.Count) throw new InvalidDataException("Demande inconnue.");
                IGameCommand command = Entries[index].Read(reader);
                if (reader.BaseStream.Position != data.Length) throw new InvalidDataException("Demande trop longue.");
                return command;
            }
            catch (Exception error) when (error is IOException || error is FormatException || error is ArgumentException)
            {
                throw new InvalidDataException("Demande illisible.", error);
            }
        }

        private static void Add<T>(Action<BinaryWriter, T> write, Func<BinaryReader, T> read) where T : IGameCommand =>
            Entries.Add(new Entry { Type = typeof(T), Write = (writer, command) => write(writer, (T)command), Read = reader => read(reader) });

        private static void Optional(BinaryWriter writer, string text)
        {
            writer.Write(text != null);
            if (text != null) writer.Write(text);
        }

        private static string Optional(BinaryReader reader) => reader.ReadBoolean() ? Text(reader) : null;

        private static string Text(BinaryReader reader)
        {
            return Protocol.ReadText(reader, MaxText);
        }

        private static double Number(BinaryReader reader)
        {
            double value = reader.ReadDouble();
            return double.IsNaN(value) || double.IsInfinity(value) ? throw new InvalidDataException("Nombre invalide.") : value;
        }

        private static T Choice<T>(BinaryReader reader) where T : Enum
        {
            object value = Enum.ToObject(typeof(T), reader.ReadInt32());
            return Enum.IsDefined(typeof(T), value) ? (T)value : throw new InvalidDataException("Choix inconnu.");
        }
    }
}
