using System;
using System.Linq;
using System.Web.Mvc;
using NymoraOtel.Models;

namespace NymoraOtel.Controllers
{
    public class HomeController : Controller
    {
        // Entity Framework Model-First Context
        private readonly NymoraModelContainer db = new NymoraModelContainer();

        // Ana Sayfa: Odalar, Deneyimler ve Yorumlar
        public ActionResult Index(string roomType = "Tümü", string status = "Tümü")
        {
            var rooms = db.RoomTypeSet.Include("Room").ToList();
            var reviews = db.ReviewSet.ToList();

            ViewBag.RoomTypes = db.RoomTypeSet.Select(r => r.Name).ToList();
            ViewBag.Reviews = reviews;
            ViewBag.SelectedType = roomType;
            ViewBag.SelectedStatus = status;

            return View(rooms);
        }

        // Yorum Ekleme
        [HttpPost]
        public ActionResult AddReview(string fullName, int rating, string comment)
        {
            if (!string.IsNullOrWhiteSpace(fullName) && !string.IsNullOrWhiteSpace(comment))
            {
                db.ReviewSet.Add(new Review
                {
                    FullName = fullName.Trim(),
                    Rating = rating,
                    Comment = comment.Trim(),
                    CreateAt = DateTime.Now
                });
                db.SaveChanges();
            }
            return RedirectToAction("Index", null, "yorumlar");
        }

        // Müşterinin kendi rezervasyonlarını gördüğü sayfa
        public ActionResult MyReservations()
        {
            if (Session["Role"]?.ToString() != "Customer" || Session["CustomerId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            int customerId = (int)Session["CustomerId"];
            var list = db.ReservationSet
                         .Include("Room.RoomType")
                         .Where(r => r.Room.Any(room => room.CustomerCustomerId == customerId))
                         .OrderByDescending(r => r.ReservationId)
                         .ToList();

            return View(list);
        }

        // Rezervasyon İptal
        [HttpPost]
        public ActionResult CancelReservation(int id)
        {
            var res = db.ReservationSet.Include("Room").FirstOrDefault(r => r.ReservationId == id);
            if (res != null)
            {
                res.Status = "İptal Edildi";
                if (res.Room != null)
                {
                    foreach (var room in res.Room)
                    {
                        room.IsAvailable = true;
                    }
                }
                db.SaveChanges();
            }
            return RedirectToAction("MyReservations");
        }

        // Rezervasyon Yapma Ekranı (GET)
        public ActionResult Reserve(int? roomTypeId)
        {
            // Giriş yapmamışsa giriş sayfasına yönlendir
            if (Session["CustomerId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            if (roomTypeId == null)
            {
                return RedirectToAction("Index");
            }

            var roomType = db.RoomTypeSet.Include("Room").FirstOrDefault(r => r.RoomTypeId == roomTypeId.Value);
            if (roomType == null)
            {
                return RedirectToAction("Index");
            }

            ViewBag.AvailableCount = roomType.Room != null ? roomType.Room.Count(r => r.IsAvailable) : 0;
            return View(roomType);
        }

        // Rezervasyon Kaydetme (POST)
        [HttpPost]
        public ActionResult Reserve(int roomTypeId, DateTime checkInDate, DateTime checkOutDate)
        {
            if (Session["CustomerId"] == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var roomType = db.RoomTypeSet.Include("Room").FirstOrDefault(r => r.RoomTypeId == roomTypeId);
            var availableRoom = roomType?.Room?.FirstOrDefault(r => r.IsAvailable);

            if (roomType == null || availableRoom == null)
            {
                TempData["Error"] = "Seçilen oda tipinde müsait oda kalmadı!";
                return RedirectToAction("Index");
            }

            if (checkOutDate <= checkInDate)
            {
                TempData["ReserveError"] = "Çıkış tarihi, giriş tarihinden sonra olmalıdır!";
                return RedirectToAction("Reserve", new { roomTypeId = roomTypeId });
            }

            int customerId = (int)Session["CustomerId"];
            int nights = (checkOutDate - checkInDate).Days;
            if (nights < 1) nights = 1;

            var reservation = new Reservation
            {
                CheckInDate = checkInDate,
                CheckOutDate = checkOutDate,
                TotalPrice = nights * roomType.Price,
                Status = "Bekliyor"
            };

            // Odayı rezervasyona ve müşteriye bağla, dolu işaretle
            availableRoom.IsAvailable = false;
            availableRoom.CustomerCustomerId = customerId;
            reservation.Room.Add(availableRoom);

            db.ReservationSet.Add(reservation);
            db.SaveChanges();

            return RedirectToAction("MyReservations");
        }
    }
}