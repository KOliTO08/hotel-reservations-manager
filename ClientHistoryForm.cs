using System;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>All previous (and future) reservations of one client - paged.</summary>
    public class ClientHistoryForm : Form
    {
        public ClientHistoryForm(Client client)
        {
            Text = $"Reservations of {client.FullName}";
            Size = new Size(900, 560);
            MinimumSize = new Size(800, 460);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Background;
            Font = Theme.Body;
            ShowInTaskbar = false;

            var reservations = Database.Reservations.Where(r => r.ClientIds.Contains(client.Id)).ToList();

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var header = Theme.CreateHeader(client.FullName,
                $"{client.Phone}  ·  {client.Email}  ·  {(client.IsAdult ? "Adult" : "Child")}  ·  " +
                $"{reservations.Count} reservation{(reservations.Count == 1 ? "" : "s")}, total {Theme.Money(reservations.Sum(r => r.TotalPrice))}", out _);

            var paged = new PagedGrid();
            var cmbStatus = paged.AddComboFilter("Status", new object[] { "All", "Upcoming", "Ongoing", "Completed" });
            paged.DataProvider = () =>
            {
                var list = reservations.Where(r => cmbStatus.SelectedIndex == 0 || ReservationsView.StatusOf(r) == (string)cmbStatus.SelectedItem!);
                return ReservationsView.BuildTable(list.OrderByDescending(r => r.CheckIn));
            };
            paged.AddAction("Details", Theme.Primary, (s, e) =>
            {
                if (paged.RequireSelection() is int id) ShowDetails(id);
            });
            paged.RowDoubleClicked += ShowDetails;

            root.Controls.Add(header, 0, 0);
            root.Controls.Add(paged, 0, 1);
            Controls.Add(root);

            paged.RefreshData();
        }

        private void ShowDetails(int id)
        {
            var r = Database.Reservations.FirstOrDefault(x => x.Id == id);
            if (r != null) using (var f = new ReservationDetailsForm(r)) f.ShowDialog(this);
        }
    }
}
