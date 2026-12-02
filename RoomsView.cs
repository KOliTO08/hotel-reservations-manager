using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Rooms list. Everybody can view; only the administrator can add / edit / delete.</summary>
    public class RoomsView : PagedGrid
    {
        private readonly ComboBox cmbCapacity, cmbType, cmbStatus;

        public RoomsView(bool isAdmin)
        {
            cmbCapacity = AddComboFilter("Capacity", new object[] { "Any", 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 70);

            var types = new object[] { "Any" }.Concat(Enum.GetValues<RoomType>().Select(t => (object)new ComboItem<RoomType>(Theme.RoomTypeName(t), t))).ToArray();
            cmbType = AddComboFilter("Type", types, 150);
            cmbStatus = AddComboFilter("Status", new object[] { "Any", "Free", "Occupied" }, 100);

            if (isAdmin)
            {
                AddAction("New", Theme.Primary, (s, e) => Create());
                AddAction("Edit", Theme.Info, (s, e) => Edit());
                AddAction("Delete", Theme.Danger, (s, e) => Delete());
                RowDoubleClicked += id => Edit();
            }
            else
            {
                ActionBar.Controls.Add(new Label
                {
                    Text = "Only the administrator can add, edit or delete rooms.",
                    Font = Theme.Small,
                    ForeColor = Theme.TextMuted,
                    AutoSize = true,
                    Margin = new System.Windows.Forms.Padding(0, 10, 0, 0)
                });
            }

            DataProvider = LoadTable;
        }

        private DataTable LoadTable()
        {
            Database.UpdateRoomAvailability();

            var t = new DataTable();
            t.Columns.Add("Id", typeof(int));
            t.Columns.Add("NUMBER", typeof(int));
            t.Columns.Add("TYPE");
            t.Columns.Add("CAPACITY", typeof(int));
            t.Columns.Add("ADULT / NIGHT");
            t.Columns.Add("CHILD / NIGHT");
            t.Columns.Add("STATUS");

            var rooms = Database.Rooms.AsEnumerable();
            if (cmbCapacity.SelectedItem is int cap) rooms = rooms.Where(r => r.Capacity == cap);
            if (cmbType.SelectedItem is ComboItem<RoomType> type) rooms = rooms.Where(r => r.Type == type.Value);
            if ((string)cmbStatus.SelectedItem! == "Free") rooms = rooms.Where(r => r.IsFree);
            if ((string)cmbStatus.SelectedItem! == "Occupied") rooms = rooms.Where(r => !r.IsFree);

            foreach (var r in rooms.OrderBy(r => r.Number))
                t.Rows.Add(r.Id, r.Number, Theme.RoomTypeName(r.Type), r.Capacity,
                    Theme.Money(r.PriceAdult), Theme.Money(r.PriceChild), r.IsFree ? "Free" : "Occupied");
            return t;
        }

        private Room? Selected()
        {
            var id = RequireSelection();
            return id == null ? null : Database.GetRoom(id.Value);
        }

        private void Create()
        {
            using var f = new RoomEditForm();
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void Edit()
        {
            var r = Selected();
            if (r == null) return;
            using var f = new RoomEditForm(r);
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void Delete()
        {
            var r = Selected();
            if (r == null) return;

            if (Database.Reservations.Any(x => x.RoomId == r.Id))
            {
                MessageBox.Show($"Room {r.Number} has reservations and cannot be deleted.", "Cannot delete",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (MessageBox.Show($"Delete room {r.Number}?", "Delete room", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            Database.Rooms.Remove(r);
            Database.SaveData();
            RefreshData();
        }
    }
}
