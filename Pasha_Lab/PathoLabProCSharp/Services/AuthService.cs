using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using PathoLabProCSharp.Data;
using PathoLabProCSharp.Models;

namespace PathoLabProCSharp.Services
{
    public class AuthService
    {
        private static User? _currentUser;

        public static User? CurrentUser => _currentUser;
        public static bool IsLoggedIn => _currentUser != null;
        public static bool IsAdmin => _currentUser?.Role.Equals("admin", StringComparison.OrdinalIgnoreCase) == true;
        public static bool IsEmployee => IsLoggedIn;

        public static string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes).ToLower();
        }

        public (bool success, string message) Login(string username, string password)
        {
            using var db = new PathoLabDbContext();
            string hash = HashPassword(password);
            var user = db.Users.FirstOrDefault(u => u.Username == username && u.PasswordHash == hash);
            if (user != null)
            {
                _currentUser = user;
                return (true, $"Welcome, {user.FullName}!");
            }
            return (false, "Invalid username or password.");
        }

        public void Logout()
        {
            _currentUser = null;
        }

        public List<User> GetAllUsers()
        {
            using var db = new PathoLabDbContext();
            return db.Users.OrderBy(u => u.Id).ToList();
        }

        public (bool success, string message) CreateUser(string username, string password, string role, string fullName)
        {
            using var db = new PathoLabDbContext();
            if (db.Users.Any(u => u.Username == username))
            {
                return (false, "Username already exists.");
            }

            var user = new User
            {
                Username = username,
                PasswordHash = HashPassword(password),
                Role = role,
                FullName = fullName
            };
            db.Users.Add(user);
            db.SaveChanges();
            return (true, "User created successfully.");
        }

        public bool DeleteUser(int userId)
        {
            using var db = new PathoLabDbContext();
            var user = db.Users.Find(userId);
            if (user != null && !user.Username.Equals("admin", StringComparison.OrdinalIgnoreCase))
            {
                db.Users.Remove(user);
                db.SaveChanges();
                return true;
            }
            return false;
        }
    }
}
