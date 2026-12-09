using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Read-only view with all details of a reservation + the list of its guests.</summary>
    public class ReservationDetailsForm : Form
    {
        public ReservationDetailsForm(Reservation r)
        {
            Text = $"Reservation #{r.Id}";
            Size = new Size(760, 600);
            MinimumSize = new Size(700, 520);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Background;
            Font = Theme.Body;
            ShowInTaskbar = false;

            var room = Database.GetRoom(r.RoomId);
            var user = Database.GetUser(r.UserId);

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(20) };
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var lblTitle = new Label { Text = $"Reservation #{r.Id}  ·  {ReservationsView.StatusOf(r)}", Font = Theme.Title, ForeColor = Theme.TextDark, AutoSize = true, Margin = new Padding(0, 0, 0, 10) };

            // ---------- stat cards ----------
            var stats = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 0, 0, 14) };
            stats.Controls.Add(Theme.CreateStatCard("Room", Theme.Primary, out var lRoom));
            stats.Controls.Add(Theme.CreateStatCard("Nights", Theme.Info, out var lNights));
            stats.Controls.Add(Theme.CreateStatCard("Guests", Theme.Warning, out var lGuests));
            stats.Controls.Add(Theme.CreateStatCard("Amount due", Theme.Success, out var lTotal));
            lRoom.Text = room?.Number.ToString() ?? "-";
            lNights.Text = r.Nights.ToString();
            lGuests.Text = r.ClientIds.Count.ToString();
            lTotal.Text = Theme.Money(r.TotalPrice);

            // ---------- details ----------
            string extras = r.AllInclusive ? "All inclusive" : r.Breakfast ? "Breakfast included" : "No extras";
            if (Pricing.HasLoyaltyDiscount(r.ClientIds.Select(Database.GetClient).Where(g => g != null).Select(g => g!), r.Id))
                extras += "  ·  Loyalty discount -5%";
            var info = new Label
            {
                AutoSize = true,
                Font = Theme.Body,
                ForeColor = Theme.TextDark,
                Margin = new Padding(0, 0, 0, 14),
                Text =
                    $"Check-in:      {r.CheckIn:dddd, dd MMM yyyy}\n" +
                    $"Check-out:    {r.CheckOut:dddd, dd MMM yyyy}\n" +
                    $"Room:           {(room == null ? "(deleted)" : $"{room.Number} - {Theme.RoomTypeName(room.Type)}, up to {room.Capacity} people, {room.PriceAdult:0.00} € adult / {room.PriceChild:0.00} € child")}\n" +
                    $"Extras:          {extras}\n" +
                    $"Booked by:    {(user == null ? "(unknown)" : $"{user.FullName} ({user.Username})")}"
            };

            // ---------- guests grid ----------
            var card = Theme.CreateCard();
            card.Dock = DockStyle.Fill;
            card.Padding = new Padding(1);
            var grid = new DataGridView { Dock = DockStyle.Fill };
            Theme.StyleGrid(grid);

            var t = new DataTable();
            t.Columns.Add("Id", typeof(int));
            t.Columns.Add("FIRST NAME");
            t.Columns.Add("LAST NAME");
            t.Columns.Add("PHONE");
            t.Columns.Add("EMAIL");
            t.Columns.Add("AGE");
            foreach (var c in r.ClientIds.Select(Database.GetClient).Where(c => c != null).Select(c => c!))
                t.Rows.Add(c.Id, c.FirstName, c.LastName, c.Phone, c.Email, c.IsAdult ? "Adult" : "Child");
            grid.DataSource = t;
            card.Controls.Add(grid);

            root.Controls.Add(lblTitle, 0, 0);
            root.Controls.Add(stats, 0, 1);
            root.Controls.Add(info, 0, 2);
            root.Controls.Add(card, 0, 3);
            Controls.Add(root);
        }
    }
}
