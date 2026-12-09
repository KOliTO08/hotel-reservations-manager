using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Reservations list. Every user has full CRUD here.</summary>
    public class ReservationsView : PagedGrid
    {
        private readonly TextBox txtGuest;
        private readonly TextBox txtRoom;
        private readonly ComboBox cmbStatus;

        public ReservationsView()
        {
            txtGuest = AddTextFilter("Guest");
            txtRoom = AddTextFilter("Room #", 70);
            cmbStatus = AddComboFilter("Status", new object[] { "All", "Upcoming", "Ongoing", "Completed" });

            AddAction("New", Theme.Primary, (s, e) => Create());
            AddAction("Edit", Theme.Info, (s, e) => Edit());
            AddAction("Details", Theme.Neutral, (s, e) => Details());
            AddAction("Delete", Theme.Danger, (s, e) => Delete());
            RowDoubleClicked += id => Details();

            DataProvider = LoadTable;
        }

        public static string StatusOf(Reservation r) =>
            r.CheckIn.Date > DateTime.Today ? "Upcoming" :
            r.CheckOut.Date > DateTime.Today ? "Ongoing" : "Completed";

        /// <summary>Turns reservations into rows for the grid (also used by the client history).</summary>
        public static DataTable BuildTable(IEnumerable<Reservation> reservations)
        {
            var t = new DataTable();
            t.Columns.Add("Id", typeof(int));
            t.Columns.Add("#", typeof(int));
            t.Columns.Add("ROOM", typeof(int));
            t.Columns.Add("CHECK-IN");
            t.Columns.Add("CHECK-OUT");
            t.Columns.Add("NIGHTS", typeof(int));
            t.Columns.Add("GUESTS");
            t.Columns.Add("EXTRAS");
            t.Columns.Add("AMOUNT");
            t.Columns.Add("BOOKED BY");
            t.Columns.Add("STATUS");

            foreach (var r in reservations)
            {
                var guests = r.ClientIds.Select(Database.GetClient).Where(c => c != null).Select(c => c!.FullName);
                string extras = r.AllInclusive ? "All inclusive" : r.Breakfast ? "Breakfast" : "-";
                if (Pricing.HasLoyaltyDiscount(r.ClientIds.Select(Database.GetClient).Where(g => g != null).Select(g => g!), r.Id))
                    extras += " (-5%)";
                t.Rows.Add(r.Id, r.Id, Database.GetRoom(r.RoomId)?.Number ?? 0,
                    r.CheckIn.ToString("dd MMM yyyy"), r.CheckOut.ToString("dd MMM yyyy"), r.Nights,
                    string.Join(", ", guests), extras, Theme.Money(r.TotalPrice),
                    Database.GetUser(r.UserId)?.Username ?? "-", StatusOf(r));
            }
            return t;
        }

        private DataTable LoadTable()
        {
            Database.UpdateRoomAvailability();   // rooms whose check-out passed become free

            string guest = txtGuest.Text.Trim();
            string room = txtRoom.Text.Trim();
            string status = (string)cmbStatus.SelectedItem!;

            var list = Database.Reservations.Where(r =>
                (guest.Length == 0 || r.ClientIds.Select(Database.GetClient)
                                       .Any(c => c != null && c.FullName.Contains(guest, StringComparison.OrdinalIgnoreCase))) &&
                (room.Length == 0 || (Database.GetRoom(r.RoomId)?.Number.ToString().Contains(room) ?? false)) &&
                (status == "All" || StatusOf(r) == status));

            // ongoing first, then upcoming, then completed (newest first)
            var ordered = list.OrderBy(r => StatusOf(r) switch { "Ongoing" => 0, "Upcoming" => 1, _ => 2 })
                              .ThenBy(r => StatusOf(r) == "Completed" ? -r.CheckIn.Ticks : r.CheckIn.Ticks);
            return BuildTable(ordered);
        }

        private Reservation? Selected()
        {
            var id = RequireSelection();
            return id == null ? null : Database.Reservations.FirstOrDefault(r => r.Id == id);
        }

        private void Create()
        {
            // a reservation needs existing clients and at least one free room
            if (Database.Clients.Count == 0)
            {
                MessageBox.Show("There are no clients yet. Add the guests in the Clients section first.", "No clients",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!Database.Rooms.Any(r => r.IsFree))
            {
                MessageBox.Show("There is no free room in the hotel at the moment.", "No free rooms",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var f = new ReservationEditForm();
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void Edit()
        {
            var r = Selected();
            if (r == null) return;
            if (StatusOf(r) == "Completed")
            {
                MessageBox.Show("Completed reservations cannot be edited.", "Notice", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            using var f = new ReservationEditForm(r);
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void Details()
        {
            var r = Selected();
            if (r == null) return;
            using var f = new ReservationDetailsForm(r);
            f.ShowDialog(this);
        }

        private void Delete()
        {
            var r = Selected();
            if (r == null) return;

            var confirm = MessageBox.Show(
                $"Delete reservation #{r.Id} (room {Database.GetRoom(r.RoomId)?.Number}, {r.CheckIn:dd MMM} - {r.CheckOut:dd MMM yyyy})?\n\nThis cannot be undone.",
                "Delete reservation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes) return;

            Database.Reservations.Remove(r);
            Database.UpdateRoomAvailability();
            Database.SaveData();
            RefreshData();
        }
    }
}
