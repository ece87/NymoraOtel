using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using NymoraOtel.Models;

namespace NymoraOtel.Controllers
{
    public class AdminController : Controller
    {
        private readonly NymoraModelContainer db = new NymoraModelContainer();

        // Admin Yetki Kontrolü
        private bool IsAdmin()
        {
            return Session["Role"] != null && Session["Role"].ToString() == "Admin";
        }

        // Yönetim Paneli Ana Sayfa (Odalar, Rezervasyonlar ve Dashboard)
        public ActionResult Index()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var roomTypes = db.RoomTypeSet.Include("Room").ToList();
            var reservations = db.ReservationSet
                                 .Include("Room.RoomType")
                                 .OrderByDescending(r => r.ReservationId)
                                 .ToList();

            var allRooms = db.RoomSet.ToList();
            ViewBag.TotalRooms = allRooms.Count;
            ViewBag.AvailableRooms = allRooms.Count(r => r.IsAvailable);
            ViewBag.OccupiedRooms = allRooms.Count(r => !r.IsAvailable);
            ViewBag.PendingResCount = reservations.Count(r => r.Status == "Bekliyor");
            ViewBag.ActiveResCount = reservations.Count(r => r.Status == "Aktif");
            ViewBag.TotalRevenue = reservations
                .Where(r => r.Status != "İptal Edildi" && r.Status != "Reddedildi")
                .Sum(r => r.TotalPrice);

            ViewBag.RoomTypes = roomTypes;
            ViewBag.Reservations = reservations;
            return View();
        }

        // Tam Sayfa: Yeni Oda Tipi Ekleme Ekranı
        public ActionResult CreateRoom()
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            return View();
        }

        [HttpPost]
        public ActionResult CreateRoom(RoomType model, string roomNumbers, HttpPostedFileBase imageFile)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            // Bilgisayardan fotoğraf seçildiyse ~/Content/Uploads klasörüne kaydet
            if (imageFile != null && imageFile.ContentLength > 0)
            {
                string uploadDir = Server.MapPath("~/Content/Uploads");
                if (!Directory.Exists(uploadDir))
                {
                    Directory.CreateDirectory(uploadDir);
                }

                string ext = Path.GetExtension(imageFile.FileName);
                string fileName = Guid.NewGuid().ToString("N") + ext;
                string fullPath = Path.Combine(uploadDir, fileName);
                imageFile.SaveAs(fullPath);

                model.ImageUrl = "/Content/Uploads/" + fileName;
            }

            if (string.IsNullOrWhiteSpace(model.ImageUrl))
                model.ImageUrl = "/Content/Uploads/default.jpg";
            if (string.IsNullOrWhiteSpace(model.Description))
                model.Description = "Konforlu ve zarif konaklama alanı.";

            if (ModelState.IsValid)
            {
                db.RoomTypeSet.Add(model);
                db.SaveChanges();

                if (!string.IsNullOrWhiteSpace(roomNumbers))
                {
                    foreach (var no in roomNumbers.Split(','))
                    {
                        var trimmed = no.Trim();
                        if (!string.IsNullOrEmpty(trimmed))
                        {
                            db.RoomSet.Add(new Room
                            {
                                RoomNumber = trimmed,
                                IsAvailable = true,
                                RoomType = model
                            });
                        }
                    }
                    db.SaveChanges();
                }

                return RedirectToAction("Index");
            }
            return View(model);
        }

        // Tam Sayfa: Oda Tipi Düzenleme Ekranı
        public ActionResult EditRoom(int? id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");
            if (id == null) return RedirectToAction("Index");

            var roomType = db.RoomTypeSet.Find(id.Value);
            if (roomType == null) return HttpNotFound();
            return View(roomType);
        }

        [HttpPost]
        public ActionResult EditRoom(RoomType model, HttpPostedFileBase imageFile)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var existing = db.RoomTypeSet.Find(model.RoomTypeId);
            if (existing != null)
            {
                existing.Name = model.Name;
                existing.Description = string.IsNullOrWhiteSpace(model.Description)
                    ? "Konforlu ve zarif konaklama alanı."
                    : model.Description;
                existing.Price = model.Price;
                existing.Capacity = model.Capacity;

                if (imageFile != null && imageFile.ContentLength > 0)
                {
                    string uploadDir = Server.MapPath("~/Content/Uploads");
                    if (!Directory.Exists(uploadDir))
                    {
                        Directory.CreateDirectory(uploadDir);
                    }

                    string ext = Path.GetExtension(imageFile.FileName);
                    string fileName = Guid.NewGuid().ToString("N") + ext;
                    string fullPath = Path.Combine(uploadDir, fileName);
                    imageFile.SaveAs(fullPath);

                    existing.ImageUrl = "/Content/Uploads/" + fileName;
                }

                db.SaveChanges();
            }

            return RedirectToAction("Index");
        }

        // Oda Tipi Silme
        [HttpPost]
        public ActionResult DeleteRoom(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var roomType = db.RoomTypeSet.Include("Room").FirstOrDefault(r => r.RoomTypeId == id);
            if (roomType != null)
            {
                if (roomType.Room != null && roomType.Room.Any())
                {
                    db.RoomSet.RemoveRange(roomType.Room);
                }
                db.RoomTypeSet.Remove(roomType);
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // Rezervasyon Onayla (Bekliyor -> Aktif)
        [HttpPost]
        public ActionResult ApproveReservation(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var res = db.ReservationSet.FirstOrDefault(r => r.ReservationId == id);
            if (res != null && res.Status == "Bekliyor")
            {
                res.Status = "Aktif";
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // Rezervasyon Reddet (Bekliyor -> Reddedildi, odayı tekrar müsait yap)
        [HttpPost]
        public ActionResult RejectReservation(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var res = db.ReservationSet.Include("Room").FirstOrDefault(r => r.ReservationId == id);
            if (res != null && res.Status == "Bekliyor")
            {
                res.Status = "Reddedildi";
                if (res.Room != null)
                {
                    foreach (var r in res.Room)
                    {
                        r.IsAvailable = true;
                    }
                }
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // Rezervasyon Çıkış Yap (Odayı tekrar müsait yap)
        [HttpPost]
        public ActionResult CheckOut(int id)
        {
            if (!IsAdmin()) return RedirectToAction("Login", "Account");

            var res = db.ReservationSet.Include("Room").FirstOrDefault(r => r.ReservationId == id);
            if (res != null)
            {
                res.Status = "Çıkış Yapıldı";
                if (res.Room != null)
                {
                    foreach (var r in res.Room)
                    {
                        r.IsAvailable = true;
                    }
                }
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}