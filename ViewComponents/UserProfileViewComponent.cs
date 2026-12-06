using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace QLessProject.ViewComponents
{
    public class UserProfileViewComponent : ViewComponent
    {
        private readonly UserManager<IdentityUser> _userManager;

        public UserProfileViewComponent(
            UserManager<IdentityUser> userManager)
        {
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync(string layoutType = "Default")
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);

            if (user == null)
            {
                return Content("");
            }

            var roles = await _userManager.GetRolesAsync(user);

            ViewBag.FullName =
                HttpContext.User.FindFirst("FullName")?.Value
                ?? user.UserName
                ?? "User";

            ViewBag.Email = user.Email;
            ViewBag.Role = roles.FirstOrDefault() ?? "User";
            ViewBag.PhoneNumber = user.PhoneNumber;
            ViewBag.LayoutType = layoutType;
            return View();
        }
    }
}