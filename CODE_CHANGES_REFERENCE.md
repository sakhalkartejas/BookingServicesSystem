# Code Changes Reference

## AdminController.cs - New Methods Added

### 1. Categories List Action
```csharp
public IActionResult Categories()
{
    var categories = _context.Categories.ToList();
    return View(categories);
}
```

### 2. Edit Category GET
```csharp
[HttpGet]
public IActionResult EditCategory(int id)
{
    var category = _context.Categories.FirstOrDefault(x => x.CategoryId == id);

    if (category == null)
        return NotFound();

    var model = new CategoryViewModel
    {
        CategoryId = category.CategoryId,
        CategoryName = category.CategoryName,
        CategoryImage = category.CategoryImage,
        IsActive = category.IsActive ?? false
    };

    return View(model);
}
```

### 3. Edit Category POST
```csharp
[HttpPost]
public IActionResult EditCategory(CategoryViewModel model, IFormFile? ImageFile)
{
    var category = _context.Categories.FirstOrDefault(x => x.CategoryId == model.CategoryId);

    if (category == null)
        return NotFound();

    category.CategoryName = model.CategoryName ?? "";
    category.IsActive = model.IsActive;

    if (ImageFile != null)
    {
        string uploadFolder =
            Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot/images");

        string fileName =
            Guid.NewGuid().ToString() +
            Path.GetExtension(ImageFile.FileName);

        string filePath =
            Path.Combine(uploadFolder, fileName);

        using (var stream =
            new FileStream(filePath, FileMode.Create))
        {
            ImageFile.CopyTo(stream);
        }

        category.CategoryImage = "/images/" + fileName;
    }

    _context.SaveChanges();

    TempData["success"] = "Category updated successfully";

    return RedirectToAction("Categories");
}
```

### 4. Delete Category
```csharp
public IActionResult DeleteCategory(int id)
{
    var category = _context.Categories.FirstOrDefault(x => x.CategoryId == id);

    if (category == null)
        return NotFound();

    _context.Categories.Remove(category);
    _context.SaveChanges();

    TempData["success"] = "Category deleted successfully";

    return RedirectToAction("Categories");
}
```

### 5. Services List Action
```csharp
public IActionResult Services()
{
    var services = _context.Services
        .Join(_context.Categories, s => s.CategoryId, c => c.CategoryId,
            (s, c) => new ServiceViewModel
            {
                ServiceId = s.ServiceId,
                ServiceName = s.ServiceName,
                ServiceImage = s.ServiceImage,
                CategoryId = s.CategoryId,
                CategoryName = c.CategoryName,
                Price = s.Price,
                IsActive = s.IsActive ?? false,
                Description = s.Description
            }).ToList();

    return View(services);
}
```

### 6. Edit Service GET
```csharp
[HttpGet]
public IActionResult EditService(int id)
{
    var service = _context.Services.FirstOrDefault(x => x.ServiceId == id);

    if (service == null)
        return NotFound();

    ViewBag.Categories =
        new SelectList(
            _context.Categories,
            "CategoryId",
            "CategoryName");

    var model = new ServiceViewModel
    {
        ServiceId = service.ServiceId,
        ServiceName = service.ServiceName,
        ServiceImage = service.ServiceImage,
        CategoryId = service.CategoryId,
        Price = service.Price,
        IsActive = service.IsActive ?? false,
        Description = service.Description
    };

    return View(model);
}
```

### 7. Edit Service POST
```csharp
[HttpPost]
public IActionResult EditService(ServiceViewModel model, IFormFile? ImageFile)
{
    var service = _context.Services.FirstOrDefault(x => x.ServiceId == model.ServiceId);

    if (service == null)
        return NotFound();

    service.ServiceName = model.ServiceName ?? "";
    service.Description = model.Description ?? "";
    service.CategoryId = model.CategoryId;
    service.Price = model.Price;
    service.IsActive = model.IsActive;

    if (ImageFile != null)
    {
        string uploadFolder =
            Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot/images");

        string fileName =
            Guid.NewGuid().ToString() +
            Path.GetExtension(ImageFile.FileName);

        string filePath =
            Path.Combine(uploadFolder, fileName);

        using (var stream =
            new FileStream(filePath, FileMode.Create))
        {
            ImageFile.CopyTo(stream);
        }

        service.ServiceImage = "/images/" + fileName;
    }

    _context.SaveChanges();

    TempData["success"] = "Service updated successfully";

    return RedirectToAction("Services");
}
```

### 8. Delete Service
```csharp
public IActionResult DeleteService(int id)
{
    var service = _context.Services.FirstOrDefault(x => x.ServiceId == id);

    if (service == null)
        return NotFound();

    _context.Services.Remove(service);
    _context.SaveChanges();

    TempData["success"] = "Service deleted successfully";

    return RedirectToAction("Services");
}
```

### 9. Update Complaint Status (AJAX)
```csharp
[HttpPost]
public JsonResult UpdateComplaintStatus(int id, string status)
{
    try
    {
        var complaint = _context.Complaints
            .FirstOrDefault(x => x.ComplaintId == id);

        if (complaint == null)
            return Json(new { success = false, message = "Complaint not found" });

        complaint.ComplaintStatus = status;

        _context.SaveChanges();

        return Json(new { success = true, message = $"Complaint marked as {status}" });
    }
    catch (Exception ex)
    {
        return Json(new { success = false, message = ex.Message });
    }
}
```

### 10. Fraud Check (AJAX)
```csharp
[HttpPost]
public JsonResult FraudCheck(int id)
{
    try
    {
        var review = _context.Reviews.FirstOrDefault(x => x.ReviewId == id);

        if (review == null)
            return Json(new { success = false, message = "Review not found" });

        review.IsFraud = !review.IsFraud;

        _context.SaveChanges();

        string message = review.IsFraud 
            ? "Review has been flagged as potentially fraudulent and will be reviewed by moderators." 
            : "Fraud flag has been removed from this review.";

        return Json(new
        {
            success = true,
            message = message,
            isFraud = review.IsFraud
        });
    }
    catch (Exception ex)
    {
        return Json(new { success = false, message = ex.Message });
    }
}
```

---

## View Fixes

### Users.cshtml - Search Input Fix
```razor
<!-- BEFORE -->
<input type="text"
       id="providerSearch"
       class="form-control w-25"
       placeholder="Search Users..." />

<!-- AFTER -->
<input type="text"
       id="userSearch"
       class="form-control w-25"
       placeholder="Search Users..." />
```

### Providers.cshtml - Button Parameter Fix
```razor
<!-- BEFORE -->
<button type="button"
        onclick="confirmBlock(@item.UserId)"
        class="btn btn-sm btn-warning">

<!-- AFTER -->
<button type="button"
        onclick="confirmBlock(@item.ProviderId)"
        class="btn btn-sm btn-warning">
```

### Payments.cshtml - AJAX Endpoint Fix
```javascript
// BEFORE
$.ajax({
    url: '/Payment/Refund',
    type: 'POST',
    // ...
});

// AFTER
$.ajax({
    url: '/Admin/Refund',
    type: 'POST',
    // ...
});
```

---

## Build Error Fixes

### Error 1: Nullable Bool in EditCategory
```csharp
// BEFORE (Compilation Error)
IsActive = category.IsActive

// AFTER (Fixed)
IsActive = category.IsActive ?? false
```

### Error 2: Nullable Bool in Services()
```csharp
// BEFORE (Compilation Error)
IsActive = s.IsActive,

// AFTER (Fixed)
IsActive = s.IsActive ?? false,
```

### Error 3: Nullable Bool in EditService
```csharp
// BEFORE (Compilation Error)
IsActive = service.IsActive,

// AFTER (Fixed)
IsActive = service.IsActive ?? false,
```

