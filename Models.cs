using System;
using System.Collections.Generic;

namespace HotelReservations
{
    // ===================== USERS (hotel employees) =====================
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;   // never store plain passwords
        public string FirstName { get; set; } = string.Empty;
        public string MiddleName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Egn { get; set; } = string.Empty;            // Bulgarian personal number (10 digits)
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public DateTime HireDate { get; set; } = DateTime.Today;
        public bool IsActive { get; set; } = true;
        public DateTime? ReleaseDate { get; set; }                 // only if the employee no longer works here
        public bool IsAdmin { get; set; }

        public string FullName => $"{FirstName} {MiddleName} {LastName}".Replace("  ", " ").Trim();

        /// <summary>A released or deactivated employee cannot use the system at all.</summary>
        public bool CanLogIn => IsActive && (ReleaseDate == null || ReleaseDate.Value.Date > DateTime.Today);
    }

    // ===================== CLIENTS (hotel guests) =====================
    public class Client
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsAdult { get; set; } = true;                  // 18+ years

        public string FullName => $"{FirstName} {LastName}";
    }

    // ===================== ROOMS =====================
    public enum RoomType
    {
        TwoSingleBeds,
        Apartment,
        DoubleBed,
        Penthouse,
        Maisonette
    }

    public class Room
    {
        public int Id { get; set; }
        public int Number { get; set; }
        public int Capacity { get; set; }
        public RoomType Type { get; set; }
        public bool IsFree { get; set; } = true;                   // updated automatically from reservations
        public decimal PriceAdult { get; set; }                    // per bed, per night
        public decimal PriceChild { get; set; }                    // per bed, per night
    }

    // ===================== RESERVATIONS =====================
    public class Reservation
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public int UserId { get; set; }                            // employee who made it
        public List<int> ClientIds { get; set; } = new List<int>();
        public DateTime CheckIn { get; set; }
        public DateTime CheckOut { get; set; }
        public bool Breakfast { get; set; }
        public bool AllInclusive { get; set; }
        public decimal TotalPrice { get; set; }

        public int Nights => Math.Max(0, (CheckOut.Date - CheckIn.Date).Days);
    }

    /// <summary>Everything that is written to the JSON "database" file.</summary>
    public class AppData
    {
        public List<User> Users { get; set; } = new List<User>();
        public List<Client> Clients { get; set; } = new List<Client>();
        public List<Room> Rooms { get; set; } = new List<Room>();
        public List<Reservation> Reservations { get; set; } = new List<Reservation>();
    }
}
