using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>
    /// The data layer. Every form talks to the data ONLY through this class.
    /// Data is kept in memory and saved to hotel_data.json next to the .exe.
    /// </summary>
    public static class Database
    {
        private static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "hotel_data.json");

        public static List<User> Users { get; private set; } = new List<User>();
        public static List<Client> Clients { get; private set; } = new List<Client>();
        public static List<Room> Rooms { get; private set; } = new List<Room>();
        public static List<Reservation> Reservations { get; private set; } = new List<Reservation>();
        public static User? CurrentUser { get; set; }

        static Database()
        {
            LoadData();
            UpdateRoomAvailability();
        }

        // ---------------- Save / Load ----------------
        public static void SaveData()
        {
            try
            {
                var data = new AppData { Users = Users, Clients = Clients, Rooms = Rooms, Reservations = Reservations };
                var options = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(FilePath, JsonSerializer.Serialize(data, options));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving data: {ex.Message}", "Save Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static void LoadData()
        {
            if (File.Exists(FilePath))
            {
                try
                {
                    var data = JsonSerializer.Deserialize<AppData>(File.ReadAllText(FilePath));
                    if (data != null && data.Users.Count > 0)
                    {
                        Users = data.Users;
                        Clients = data.Clients;
                        Rooms = data.Rooms;
                        Reservations = data.Reservations;
                        return;
                    }
                }
                catch
                {
                    // corrupted file -> fall back to the demo data below
                }
            }
            InitializeDefaults();
        }

        /// <summary>Returns the next free Id for a list (max + 1).</summary>
        public static int NextId<T>(IEnumerable<T> list, Func<T, int> id) => list.Any() ? list.Max(id) + 1 : 1;

        // ---------------- Lookups ----------------
        public static Room? GetRoom(int id) => Rooms.FirstOrDefault(r => r.Id == id);
        public static User? GetUser(int id) => Users.FirstOrDefault(u => u.Id == id);
        public static Client? GetClient(int id) => Clients.FirstOrDefault(c => c.Id == id);

        // ---------------- Room availability ----------------

        /// <summary>
        /// A room is "occupied" while it has a reservation that has not ended yet.
        /// After the check-out date passes, the room is automatically marked as free again.
        /// Called on start-up and every time a list is refreshed.
        /// </summary>
        public static void UpdateRoomAvailability()
        {
            bool changed = false;
            foreach (var room in Rooms)
            {
                bool busy = Reservations.Any(r => r.RoomId == room.Id &&
                                                  r.CheckIn.Date <= DateTime.Today &&
                                                  r.CheckOut.Date > DateTime.Today);
                if (room.IsFree == busy)
                {
                    room.IsFree = !busy;
                    changed = true;
                }
            }
            if (changed) SaveData();
        }

        /// <summary>True if the room has no other reservation that overlaps [checkIn, checkOut).</summary>
        public static bool IsRoomAvailable(int roomId, DateTime checkIn, DateTime checkOut, int ignoreReservationId = 0)
        {
            return !Reservations.Any(r => r.RoomId == roomId &&
                                          r.Id != ignoreReservationId &&
                                          r.CheckIn.Date < checkOut.Date &&
                                          checkIn.Date < r.CheckOut.Date);
        }

        // ---------------- Demo data (first start) ----------------
        private static void InitializeDefaults()
        {
            Users = new List<User>
            {
                new User { Id = 1, Username = "admin", PasswordHash = PasswordHasher.Hash("admin123"), IsAdmin = true,
                           FirstName = "Ivan", MiddleName = "Petrov", LastName = "Ivanov", Egn = "8001010008",
                           Phone = "0888123456", Email = "admin@hotel.bg", HireDate = new DateTime(2020, 1, 15) },
                new User { Id = 2, Username = "employee", PasswordHash = PasswordHasher.Hash("employee123"),
                           FirstName = "Maria", MiddleName = "Georgieva", LastName = "Dimitrova", Egn = "9505150008",
                           Phone = "0899765432", Email = "maria@hotel.bg", HireDate = new DateTime(2023, 6, 1) },
                new User { Id = 3, Username = "former", PasswordHash = PasswordHasher.Hash("former123"),
                           FirstName = "Georgi", MiddleName = "Stoyanov", LastName = "Kolev", Egn = "8812120006",
                           Phone = "0877111222", Email = "georgi@hotel.bg", HireDate = new DateTime(2021, 3, 1),
                           IsActive = false, ReleaseDate = new DateTime(2025, 9, 30) }
            };

            Rooms = new List<Room>
            {
                new Room { Id = 1, Number = 101, Capacity = 2, Type = RoomType.TwoSingleBeds, PriceAdult = 50, PriceChild = 25 },
                new Room { Id = 2, Number = 102, Capacity = 2, Type = RoomType.DoubleBed,     PriceAdult = 60, PriceChild = 30 },
                new Room { Id = 3, Number = 201, Capacity = 4, Type = RoomType.Apartment,     PriceAdult = 80, PriceChild = 40 },
                new Room { Id = 4, Number = 301, Capacity = 5, Type = RoomType.Maisonette,    PriceAdult = 95, PriceChild = 45 },
                new Room { Id = 5, Number = 401, Capacity = 6, Type = RoomType.Penthouse,     PriceAdult = 150, PriceChild = 70 }
            };

            Clients = new List<Client>
            {
                new Client { Id = 1, FirstName = "Petar",  LastName = "Petrov",   Phone = "0888000111", Email = "petar@mail.bg",  IsAdult = true },
                new Client { Id = 2, FirstName = "Elena",  LastName = "Petrova",  Phone = "0888000222", Email = "elena@mail.bg",  IsAdult = true },
                new Client { Id = 3, FirstName = "Niki",   LastName = "Petrov",   Phone = "0888000333", Email = "niki@mail.bg",   IsAdult = false },
                new Client { Id = 4, FirstName = "Stefan", LastName = "Todorov",  Phone = "0899000444", Email = "stefan@mail.bg", IsAdult = true }
            };

            var r1 = new Reservation
            {
                Id = 1, RoomId = 3, UserId = 3, ClientIds = new List<int> { 1, 2, 3 },
                CheckIn = DateTime.Today.AddDays(-1), CheckOut = DateTime.Today.AddDays(3), Breakfast = true
            };
            r1.TotalPrice = Pricing.Calculate(GetRoom(r1.RoomId)!, r1.ClientIds.Select(id => GetClient(id)!), r1.Nights, r1.Breakfast, r1.AllInclusive);

            var r2 = new Reservation
            {
                Id = 2, RoomId = 2, UserId = 2, ClientIds = new List<int> { 4 },
                CheckIn = DateTime.Today.AddDays(-10), CheckOut = DateTime.Today.AddDays(-7), AllInclusive = true
            };
            r2.TotalPrice = Pricing.Calculate(GetRoom(r2.RoomId)!, r2.ClientIds.Select(id => GetClient(id)!), r2.Nights, r2.Breakfast, r2.AllInclusive);

            Reservations = new List<Reservation> { r1, r2 };
            SaveData();
        }
    }

    // ===================== PRICE CALCULATION =====================
    public static class Pricing
    {
        // Extras are per person, per night
        public const decimal BreakfastPerPerson = 15m;
        public const decimal AllInclusivePerPerson = 40m;   // already contains breakfast

        /// <summary>
        /// total = nights * sum(bed price for every guest)  +  extras.
        /// Adults pay the adult bed price, children pay the child bed price.
        /// All inclusive already contains breakfast, so breakfast is not charged twice.
        /// </summary>
        public static decimal Calculate(Room room, IEnumerable<Client> guests, int nights, bool breakfast, bool allInclusive, int reservationId = 0)
        {
            var list = guests.ToList();
            decimal perNight = list.Sum(g => g.IsAdult ? room.PriceAdult : room.PriceChild);

            decimal extraPerPerson = allInclusive ? AllInclusivePerPerson : breakfast ? BreakfastPerPerson : 0m;
            perNight += extraPerPerson * list.Count;

            decimal total = perNight * nights;

            // Loyalty: if ANY guest in the room has visited the hotel 3 or more times before,
            // 5% off the TOTAL cost of the room (all guests, extras included).
            if (HasLoyaltyDiscount(list, reservationId))
                total = total - total * LoyaltyDiscount;

            return total;
        }

        public const int LoyaltyVisits = 3;

        /// <summary>True when at least one guest has visited the hotel 3 or more times before.</summary>
        public static bool HasLoyaltyDiscount(IEnumerable<Client> guests, int reservationId = 0)
        {
            int visit = guests.Select(g => VisitsOf(g.Id, reservationId)).DefaultIfEmpty(0).Max();
            return visit >= LoyaltyVisits;
        }
        public const decimal LoyaltyDiscount = 0.05m;

        /// <summary>Number of earlier reservations of the client (only reservations created before the one being calculated).</summary>
        public static int VisitsOf(int clientId, int excludeReservationId = 0)
            => Database.Reservations.Count(r => (excludeReservationId == 0 || r.Id < excludeReservationId) && r.ClientIds.Contains(clientId));
    }

    // ===================== PASSWORDS =====================
    /// <summary>PBKDF2 hashing: stored as "salt:hash" (both Base64).</summary>
    public static class PasswordHasher
    {
        private const int SaltSize = 16, KeySize = 32, Iterations = 100_000;

        public static string Hash(string password)
        {
            byte[] salt = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
            return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(key)}";
        }

        public static bool Verify(string password, string stored)
        {
            var parts = stored.Split(':');
            if (parts.Length != 2) return false;
            try
            {
                byte[] salt = Convert.FromBase64String(parts[0]);
                byte[] expected = Convert.FromBase64String(parts[1]);
                byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch { return false; }
        }
    }
}
