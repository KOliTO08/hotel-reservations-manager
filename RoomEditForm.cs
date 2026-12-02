using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Add / edit a room (administrator only).</summary>
    public class RoomEditForm : EditDialog
    {
        private readonly Room? existing;
        private readonly NumericUpDown numNumber, numCapacity, numAdult, numChild;
        private readonly ComboBox cmbType;

        public RoomEditForm(Room? room = null) : base(room == null ? "New room" : "Edit room", 480)
        {
            existing = room;

            numNumber   = AddField("Room number", new NumericUpDown { Minimum = 1, Maximum = 9999, Font = Theme.Input });
            numCapacity = AddField("Capacity (people)", new NumericUpDown { Minimum = 1, Maximum = 10, Font = Theme.Input });
            cmbType     = AddField("Type", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Input });
            numAdult    = AddField("Price / adult bed", new NumericUpDown { Minimum = 0, Maximum = 10000, DecimalPlaces = 2, Increment = 5, Font = Theme.Input });
            numChild    = AddField("Price / child bed", new NumericUpDown { Minimum = 0, Maximum = 10000, DecimalPlaces = 2, Increment = 5, Font = Theme.Input });
            AddNote("Prices are per bed, per night (in €). Free / occupied is updated automatically from the reservations.");

            foreach (RoomType t in Enum.GetValues<RoomType>())
                cmbType.Items.Add(new ComboItem<RoomType>(Theme.RoomTypeName(t), t));

            if (room != null)
            {
                numNumber.Value = room.Number;
                numCapacity.Value = room.Capacity;
                cmbType.SelectedIndex = (int)room.Type;
                numAdult.Value = room.PriceAdult;
                numChild.Value = room.PriceChild;
            }
            else
            {
                numNumber.Value = Database.Rooms.Any() ? Math.Min(9999, Database.Rooms.Max(r => r.Number) + 1) : 101;
                numCapacity.Value = 2;
                cmbType.SelectedIndex = 0;
                numAdult.Value = 50;
                numChild.Value = 25;
            }
        }

        protected override List<string> Save()
        {
            var errors = new List<string>();
            int number = (int)numNumber.Value;
            int capacity = (int)numCapacity.Value;

            if (Database.Rooms.Any(r => r.Number == number && r.Id != existing?.Id))
                errors.Add($"Room number {number} already exists.");
            if (numAdult.Value <= 0) errors.Add("Adult price must be greater than 0.");
            if (numChild.Value <= 0) errors.Add("Child price must be greater than 0.");
            if (numChild.Value > numAdult.Value) errors.Add("Child price cannot be higher than the adult price.");

            // capacity cannot become smaller than an existing (not finished) reservation
            if (existing != null && Database.Reservations.Any(r => r.RoomId == existing.Id &&
                    r.CheckOut.Date > DateTime.Today && r.ClientIds.Count > capacity))
                errors.Add("There is an active reservation with more guests than the new capacity.");

            if (errors.Count > 0) return errors;

            var room = existing ?? new Room { Id = Database.NextId(Database.Rooms, x => x.Id) };
            room.Number = number;
            room.Capacity = capacity;
            room.Type = ((ComboItem<RoomType>)cmbType.SelectedItem!).Value;
            room.PriceAdult = numAdult.Value;
            room.PriceChild = numChild.Value;

            if (existing == null) Database.Rooms.Add(room);
            Database.UpdateRoomAvailability();
            Database.SaveData();
            return errors;
        }
    }

    /// <summary>Item for ComboBox / ListBox: shows Text, keeps a Value behind it.</summary>
    public class ComboItem<T>
    {
        public string Text { get; }
        public T Value { get; }
        public ComboItem(string text, T value) { Text = text; Value = value; }
        public override string ToString() => Text;
    }
}
