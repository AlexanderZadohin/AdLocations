using Microsoft.AspNetCore.Mvc;
using AdLocations.Api.Services;
using AdLocations.Api.Dto;

var builder = WebApplication.CreateBuilder(args);

// in-memory store
builder.Services.AddSingleton<AdSiteStore>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Swagger UI в Dev
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// POST /api/sites/upload — TXT (multipart/form-data или raw text/plain)
app.MapPost("/api/sites/upload", async ([FromServices] AdSiteStore store, HttpRequest request) =>
{
    Stream? input;

    if (request.HasFormContentType)
    {
        var form = await request.ReadFormAsync();
        var file = form.Files["file"] ?? form.Files.FirstOrDefault();
        if (file is null)
            return Results.BadRequest(new { error = "Missing file field 'file'" });

        input = file.OpenReadStream();
    }
    else
    {
        input = request.Body; // raw text/plain
    }

    var (valid, errors, total) = await UploadParsers.FromPlainTextAsync(input);
    store.ReplaceAll(valid); // полная замена

    return Results.Ok(new UploadResult
    {
        Total = total,
        Loaded = valid.Count,
        Skipped = errors.Count,
        Errors = errors.Take(50).ToList()
    });
});

// GET /api/sites?location=/ru/...
app.MapGet("/api/sites", ([FromServices] AdSiteStore store, [FromQuery] string? location) =>
{
    if (string.IsNullOrWhiteSpace(location))
        return Results.BadRequest(new { error = "Query parameter 'location' is required" });

    var items = store.GetByLocationHierarchical(location);
    return Results.Ok(items);
});

app.Run();
