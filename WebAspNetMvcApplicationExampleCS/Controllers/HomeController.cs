using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

using Microsoft.AspNetCore.Mvc;

using WebAspNetMvcApplicationExampleCS.Models;

namespace WebAspNetMvcApplicationExampleCS.Controllers {
    /// <summary>
    /// The default page that demonstrates dynamic generation of a CAD drawing.
    /// All of drawing/image generation happens in class <see cref="CadGenerationParameters"/>
    /// and for image generation using an HTTP handler see class <see cref="ImageHttpHandler"/>.
    /// </summary>
    public class HomeController : Controller {
        public ActionResult Index() {
            return View(new CadGenerationParameters());
        }

        [HttpPost]
        public ActionResult Index(CadGenerationParameters model) {
            return View(model);
        }

        public ActionResult About() {
            ViewBag.Message = "Your application description page.";
            return View();
        }

        public ActionResult Contact() {
            ViewBag.Message = "Your contact page.";
            return View();
        }
    }
}