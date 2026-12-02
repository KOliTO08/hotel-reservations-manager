using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>
    /// Main window after login:
    ///   [ header .............................................. Log out ]
    ///   [ sidebar ] [ stat cards                                        ]
    ///   [  menu   ] [ current section (Reservations / Clients / ...)    ]
    /// The "Employees" section is shown ONLY to the administrator.
    /// </summary>
    public class MainDashboard : Form
    {
        private readonly Panel content = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
        private readonly Dictionary<string, PagedGrid> views = new Dictionary<string, PagedGrid>();
        private readonly List<Button> navButtons = new List<Button>();
        private Label lblSection = null!;
        private Label lblFree = null!, lblOccupied = null!, lblGuests = null!, lblUpcoming = null!;

        public MainDashboard()
        {
            var user = Database.CurrentUser!;
            bool isAdmin = user.IsAdmin;

            Text = "Hotel Reservations Manager";
            Size = new Size(1200, 760);
            MinimumSize = new Size(1080, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            Font = Theme.Body;

            // ---------- views ----------
            views["Reservations"] = new ReservationsView();
            views["Clients"] = new ClientsView();
            views["Rooms"] = new RoomsView(isAdmin);
            if (isAdmin) views["Employees"] = new UsersView();

            // ---------- root layout ----------
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Margin = Padding.Empty, Padding = Padding.Empty };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 200));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));    // header
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));   // section title + stats
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));    // content

            // header
            var btnLogout = Theme.CreateButton("Log out", Theme.PrimaryDark, 110, 36);
            btnLogout.Click += (s, e) => DialogResult = DialogResult.Retry;
            var header = Theme.CreateHeader("Hotel Reservations Manager",
                $"Signed in as {user.FullName} ({user.Username})  ·  {(isAdmin ? "Administrator" : "Employee")}", out _, btnLogout);
            root.Controls.Add(header, 0, 0);
            root.SetColumnSpan(header, 2);

            // sidebar
            var sidebar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, BackColor = Theme.Sidebar, Padding = new Padding(0, 20, 0, 0), Margin = Padding.Empty };
            foreach (var name in views.Keys)
            {
                var b = new Button
                {
                    Text = "   " + name,
                    Tag = name,
                    Width = 200,
                    Height = 48,
                    FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White,
                    BackColor = Theme.Sidebar,
                    Font = Theme.BodyBold,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand,
                    Margin = Padding.Empty,
                    UseVisualStyleBackColor = false
                };
                b.FlatAppearance.BorderSize = 0;
                b.FlatAppearance.MouseOverBackColor = Theme.SidebarHover;
                b.Click += (s, e) => ShowView((string)((Button)s!).Tag!);
                navButtons.Add(b);
                sidebar.Controls.Add(b);
            }
            root.Controls.Add(sidebar, 0, 1);
            root.SetRowSpan(sidebar, 2);

            // section title + stat cards
            var top = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(20, 14, 20, 0), Margin = Padding.Empty };
            lblSection = new Label { Font = Theme.Title, ForeColor = Theme.TextDark, AutoSize = true, Margin = new Padding(0, 0, 0, 10) };
            var stats = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            stats.Controls.Add(Theme.CreateStatCard("Free rooms", Theme.Success, out lblFree));
            stats.Controls.Add(Theme.CreateStatCard("Occupied rooms", Theme.Danger, out lblOccupied));
            stats.Controls.Add(Theme.CreateStatCard("Guests in hotel", Theme.Info, out lblGuests));
            stats.Controls.Add(Theme.CreateStatCard("Upcoming", Theme.Warning, out lblUpcoming));
            top.Controls.Add(lblSection);
            top.Controls.Add(stats);
            root.Controls.Add(top, 1, 1);

            root.Controls.Add(content, 1, 2);
            Controls.Add(root);

            // refresh numbers every time we come back to this window (e.g. after a dialog closes)
            Activated += (s, e) => UpdateStats();

            ShowView("Reservations");
        }

        private void ShowView(string name)
        {
            content.Controls.Clear();
            var view = views[name];
            content.Controls.Add(view);
            view.RefreshData();

            lblSection.Text = name;
            foreach (var b in navButtons)
            {
                bool active = (string)b.Tag! == name;
                b.BackColor = active ? Theme.Primary : Theme.Sidebar;
                b.FlatAppearance.MouseOverBackColor = active ? Theme.Primary : Theme.SidebarHover;
            }
            UpdateStats();
        }

        private void UpdateStats()
        {
            Database.UpdateRoomAvailability();
            lblFree.Text = Database.Rooms.Count(r => r.IsFree).ToString();
            lblOccupied.Text = Database.Rooms.Count(r => !r.IsFree).ToString();
            lblGuests.Text = Database.Reservations
                .Where(r => ReservationsView.StatusOf(r) == "Ongoing")
                .Sum(r => r.ClientIds.Count).ToString();
            lblUpcoming.Text = Database.Reservations.Count(r => ReservationsView.StatusOf(r) == "Upcoming").ToString();
        }
    }
}
