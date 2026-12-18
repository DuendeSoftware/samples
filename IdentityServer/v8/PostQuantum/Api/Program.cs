// Copyright (c) Duende Software. All rights reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

var authority = Environment.GetEnvironmentVariable("IDENTITYSERVER_URL") ?? "https://localhost:5001";

builder.Services.AddAuthentication("token")
    .AddJwtBearer("token", options =>
    {
        options.Authority = authority;
        options.RequireHttpsMetadata = authority.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
        options.MapInboundClaims = false;
        options.TokenValidationParameters.ValidAudiences = ["pqc-api", "classic-api"];
        options.TokenValidationParameters.ValidTypes = ["at+jwt"];
    });

builder.Services.AddAuthorization();

var app = builder.Build();

app.MapDefaultEndpoints();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/identity", (HttpContext context) =>
    context.User.Claims.Select(c => new { c.Type, c.Value }))
    .RequireAuthorization();

app.Run();
