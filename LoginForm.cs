using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    // LoginForm = the first window. Only active, not-released employees may enter.
    public class LoginForm : Form
    {
        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private Button btnLogin = null!;

        public LoginForm()
        {
            InitializeComponentManually();
        }

        private void InitializeComponentManually()
        {
            Text = "Login - Hotel Reservations Manager";
            ClientSize = new Size(760, 440);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = Theme.Surface;
            Font = Theme.Body;

            // ---------- Left colored side (branding) ----------
            var brand = new Panel { Left = 0, Top = 0, Width = 320, Height = 440, BackColor = Theme.Primary };
            var lblApp = new Label { Text = "Hotel\nReservations", Font = Theme.Hero, ForeColor = Color.White, AutoSize = true, Left = 36, Top = 120 };
            var lblTagline = new Label
            {
                Text = "Rooms, guests and bookings\nmanaged in one place.",
                Font = Theme.Body,
                ForeColor = Theme.PrimarySoft,
                AutoSize = true,
                Left = 40,
                Top = 235
            };
            brand.Controls.Add(lblApp);
            brand.Controls.Add(lblTagline);

            // ---------- Right side (sign-in form) ----------
            int x = 370, w = 340;

            var lblWelcome = new Label { Text = "Welcome back", Font = Theme.Title, ForeColor = Theme.TextDark, AutoSize = true, Left = x - 3, Top = 60 };
            var lblSub = new Label { Text = "Sign in to continue", Font = Theme.Body, ForeColor = Theme.TextMuted, AutoSize = true, Left = x, Top = 96 };

            var lblUser = new Label { Text = "Username", Font = Theme.BodyBold, ForeColor = Theme.TextDark, AutoSize = true, Left = x, Top = 140 };
            txtUsername = new TextBox { Left = x, Top = 164, Width = w, Font = Theme.Input, BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "Enter your username" };

            var lblPass = new Label { Text = "Password", Font = Theme.BodyBold, ForeColor = Theme.TextDark, AutoSize = true, Left = x, Top = 210 };
            txtPassword = new TextBox { Left = x, Top = 234, Width = w, Font = Theme.Input, BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true, PlaceholderText = "Enter your password" };

            btnLogin = Theme.CreateButton("Sign in", Theme.Primary, w, 44);
            btnLogin.Left = x;
            btnLogin.Top = 290;
            btnLogin.Click += btnLogin_Click;

            var lblHint = new Label
            {
                Text = "Demo accounts:  admin / admin123   ·   employee / employee123\nReleased employee (no access):  former / former123",
                Font = Theme.Small,
                ForeColor = Theme.TextMuted,
                AutoSize = true,
                Left = x,
                Top = 350
            };

            Controls.AddRange(new Control[] { brand, lblWelcome, lblSub, lblUser, txtUsername, lblPass, txtPassword, btnLogin, lblHint });

            AcceptButton = btnLogin; // pressing Enter = clicking Sign in
            Shown += (s, e) => txtUsername.Focus();
        }

        private void btnLogin_Click(object? sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;

            var user = Database.Users.FirstOrDefault(u =>
                u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) &&
                PasswordHasher.Verify(password, u.PasswordHash));

            if (user == null)
            {
                MessageBox.Show("Invalid username or password.", "Login Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassword.Clear();
                txtPassword.Focus();
                return;
            }

            // Released / inactive employees stay in the database, but get no access at all
            if (!user.CanLogIn)
            {
                MessageBox.Show("This account is inactive or the employee has been released.\nAccess to the system is denied.",
                    "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                txtPassword.Clear();
                return;
            }

            Database.CurrentUser = user;
            Hide();

            DialogResult result = new MainDashboard().ShowDialog();

            if (result == DialogResult.Retry)
            {
                // User pressed "Log out" -> come back to the login screen
                Database.CurrentUser = null;
                txtPassword.Clear();
                Show();
                txtUsername.Focus();
            }
            else
            {
                // User closed the dashboard with X -> exit the app
                Close();
            }
        }
    }
}
