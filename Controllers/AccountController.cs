using System.Linq;
using System.Web.Mvc;
using NymoraOtel.Models;

namespace NymoraOtel.Controllers
{
    public class AccountController : Controller
    {
        private readonly NymoraModelContainer db = new NymoraModelContainer();

        // Tam Sayfa Giriş Ekranı (Müşteri ve Admin sekmeleri)
        public ActionResult Login()
        {
            return View();
        }

        // Müşteri Girişi
        [HttpPost]
        public ActionResult CustomerLogin(string email, string password)
        {
            var customer = db.CustomerSet.FirstOrDefault(c => c.Email == email && c.Password == password);
            if (customer != null)
            {
                Session["Role"] = "Customer";
                Session["CustomerId"] = customer.CustomerId;
                Session["CustomerName"] = customer.FullName;
                return RedirectToAction("MyReservations", "Home");
            }

            TempData["LoginError"] = "E-posta veya şifre hatalı!";
            TempData["ActiveTab"] = "customer";
            return RedirectToAction("Login");
        }

        // Yeni Müşteri Kaydı
        [HttpPost]
        public ActionResult Register(string fullName, string email, string phone, string password)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                TempData["LoginError"] = "Lütfen tüm zorunlu alanları doldurun!";
                TempData["ActiveTab"] = "register";
                return RedirectToAction("Login");
            }

            if (db.CustomerSet.Any(c => c.Email == email.Trim()))
            {
                TempData["LoginError"] = "Bu e-posta adresi zaten kayıtlı!";
                TempData["ActiveTab"] = "register";
                return RedirectToAction("Login");
            }

            var customer = new Customer
            {
                FullName = fullName.Trim(),
                Email = email.Trim(),
                Phone = string.IsNullOrWhiteSpace(phone) ? "-" : phone.Trim(),
                Password = password
            };

            db.CustomerSet.Add(customer);
            db.SaveChanges();

            // Kayıt olduktan sonra otomatik giriş yap ve Rezervasyonlarım sayfasına yönlendir
            Session["Role"] = "Customer";
            Session["CustomerId"] = customer.CustomerId;
            Session["CustomerName"] = customer.FullName;

            return RedirectToAction("MyReservations", "Home");
        }

        // Yönetici (Admin) Girişi
        [HttpPost]
        public ActionResult AdminLogin(string username, string password)
        {
            if (username == "admin" && password == "1234")
            {
                Session["Role"] = "Admin";
                Session["CustomerId"] = null;
                return RedirectToAction("Index", "Admin");
            }

            TempData["LoginError"] = "Kullanıcı adı veya şifre hatalı!";
            TempData["ActiveTab"] = "admin";
            return RedirectToAction("Login");
        }

        // Çıkış Yap
        public ActionResult Logout()
        {
            Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}