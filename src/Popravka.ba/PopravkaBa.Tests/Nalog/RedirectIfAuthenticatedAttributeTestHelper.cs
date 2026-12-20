using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace PopravkaBa.Tests.Nalog;

// Pomoćne metode za testove filtera RedirectIfAuthenticated
internal static class RedirectIfAuthenticatedAttributeTestHelper
{
    // Kontekst akcije sa zadanim korisnikom, kakav filter dobije prije izvršavanja akcije
    internal static ActionExecutingContext Kontekst(ClaimsPrincipal korisnik)
    {
        var http = new DefaultHttpContext { User = korisnik };
        var akcija = new ActionContext(http, new RouteData(), new ActionDescriptor());
        return new ActionExecutingContext(akcija, new List<IFilterMetadata>(), new Dictionary<string, object?>(), new object());
    }
}
