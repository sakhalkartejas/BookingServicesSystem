# Service & Category Image System - Visual Guide

## System Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                    ADMIN CONTROLLER                         │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  CreateService/EditService (POST)                           │
│        │                                                    │
│        ├─> Generate GUID: "a1b2c3d4-e5f6-g7h8"             │
│        │                                                    │
│        ├─> Save to:                                         │
│        │   wwwroot/images/services/a1b2c3d4-e5f6-g7h8.jpg  │
│        │                                                    │
│        └─> Store in DB: "/images/services/guid.jpg"        │
│                                                              │
│  CreateCategory/EditCategory (POST)                         │
│        │                                                    │
│        ├─> Generate GUID: "b2c3d4e5-f6g7-h8i9"             │
│        │                                                    │
│        ├─> Save to:                                         │
│        │   wwwroot/images/categories/b2c3d4e5-f6g7-h8i9.jpg│
│        │                                                    │
│        └─> Store in DB: "/images/categories/guid.jpg"      │
│                                                              │
└─────────────────────────────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────┐
│                    DATABASE (SQL)                           │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  Services Table:                                            │
│  ┌─────────────────────────────────────────────────────┐   │
│  │ ServiceId │ ServiceName │ ServiceImage              │   │
│  ├─────────────────────────────────────────────────────┤   │
│  │ 1         │ Plumbing    │ /images/services/guid1.jpg│   │
│  │ 2         │ Cleaning    │ /images/services/guid2.jpg│   │
│  └─────────────────────────────────────────────────────┘   │
│                                                              │
│  Categories Table:                                          │
│  ┌─────────────────────────────────────────────────────┐   │
│  │ CategoryId │ CategoryName │ CategoryImage            │   │
│  ├─────────────────────────────────────────────────────┤   │
│  │ 1          │ Maintenance  │ /images/categories/cat1.jpg  │
│  │ 2          │ Repair       │ /images/categories/cat2.jpg  │
│  └─────────────────────────────────────────────────────┘   │
│                                                              │
└─────────────────────────────────────────────────────────────┘
                           │
                           ▼
┌─────────────────────────────────────────────────────────────┐
│                    VIEWS (Razor/HTML)                       │
├─────────────────────────────────────────────────────────────┤
│                                                              │
│  ServicesByCategory.cshtml                                  │
│  ┌─────────────────────────────────────────────────────┐   │
│  │ @foreach (var item in Model)                        │   │
│  │ {                                                   │   │
│  │   <img src="@item.ServiceImage"                     │   │
│  │        alt="@item.ServiceName" />                   │   │
│  │ }                                                   │   │
│  │                                                     │   │
│  │ Result: Displays /images/services/guid.jpg ✓       │   │
│  └─────────────────────────────────────────────────────┘   │
│                                                              │
│  Admin/Services.cshtml                                      │
│  ┌─────────────────────────────────────────────────────┐   │
│  │ @foreach (var item in Model)                        │   │
│  │ {                                                   │   │
│  │   <img src="@item.ServiceImage"                     │   │
│  │        alt="@item.ServiceName" />                   │   │
│  │ }                                                   │   │
│  │                                                     │   │
│  │ Result: Displays /images/services/guid.jpg ✓       │   │
│  └─────────────────────────────────────────────────────┘   │
│                                                              │
└─────────────────────────────────────────────────────────────┘
```

## File System Structure

```
BookingService.UI/
│
├── wwwroot/
│   ├── images/
│   │   ├── categories/
│   │   │   ├── b2c3d4e5-f6g7-h8i9.jpg (Category 1)
│   │   │   ├── c3d4e5f6-g7h8-i9j0.jpg (Category 2)
│   │   │   └── ...
│   │   │
│   │   ├── services/
│   │   │   ├── a1b2c3d4-e5f6-g7h8.jpg (Service 1)
│   │   │   ├── b2c3d4e5-f6g7-h8i9.jpg (Service 2)
│   │   │   └── ...
│   │   │
│   │   └── [other folders]
│   │
│   ├── css/
│   ├── js/
│   └── lib/
│
├── Controllers/
│   ├── AdminController.cs ──────────┐
│   └── UserController.cs            │ Upload/Store
│                                    │
├── Views/                           │
│   ├── Admin/                       │
│   │   └── Services.cshtml ─────────┤
│   │                                │
│   ├── User/                        │
│   │   └── ServicesByCategory.cshtml┤
│   │                                │
│   └── ...                          │
│                                    │
└── Models/                          │
    └── Service.cs ──────────────────┘
```

## Data Flow Example

### Creating a Service with Image

```
Step 1: Admin uploads image file
┌────────────────┐
│  plumbing.jpg  │ (2.5 MB)
└────────────────┘
         │
         ▼
Step 2: Generate unique filename
┌─────────────────────────────────┐
│ GUID: a1b2c3d4-e5f6-g7h8        │
│ Extension: .jpg                 │
│ Result: a1b2c3d4-e5f6-g7h8.jpg │
└─────────────────────────────────┘
         │
         ▼
Step 3: Save to disk
┌──────────────────────────────────────┐
│ Location:                            │
│ wwwroot/images/services/             │
│ a1b2c3d4-e5f6-g7h8.jpg              │
└──────────────────────────────────────┘
         │
         ▼
Step 4: Store path in database
┌──────────────────────────────────────┐
│ ServiceImage: /images/services/      │
│              a1b2c3d4-e5f6-g7h8.jpg  │
└──────────────────────────────────────┘
         │
         ▼
Step 5: Display in view
┌────────────────────────────────────────────┐
│ <img src="/images/services/               │
│          a1b2c3d4-e5f6-g7h8.jpg" />      │
│                                            │
│ Browser downloads image from static folder │
└────────────────────────────────────────────┘
```

## Folder Creation Flow

```
Upload triggers controller action
         │
         ▼
┌─────────────────────────────────────────┐
│ Check if folder exists:                 │
│ wwwroot/images/services/                │
└─────────────────────────────────────────┘
         │
    ┌────┴────┐
    │          │
   YES        NO
    │          │
    │          ▼
    │    ┌─────────────────────────────┐
    │    │ Create directory:           │
    │    │ Directory.CreateDirectory() │
    │    └─────────────────────────────┘
    │          │
    └────┬─────┘
         │
         ▼
┌─────────────────────────────────────────┐
│ Save file to folder                     │
└─────────────────────────────────────────┘
```

## View Rendering Flow

```
User requests ServicesByCategory page
         │
         ▼
┌──────────────────────────────┐
│ Controller retrieves services│
│ from database               │
└──────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────────────────┐
│ ServiceViewModel[]:                              │
│ [                                                │
│   {ServiceId: 1, ServiceImage: /images/...},   │
│   {ServiceId: 2, ServiceImage: /images/...}    │
│ ]                                                │
└──────────────────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│ View iterates through models        │
│ @foreach (var item in Model)        │
└──────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│ Renders HTML:                       │
│ <img src="/images/services/guid.jpg"│
└──────────────────────────────────────┘
         │
         ▼
┌──────────────────────────────────────┐
│ Browser sees image URL and          │
│ requests from static files          │
└──────────────────────────────────────┘
         │
         ▼
┌────────────────────────────────────────┐
│ ASP.NET Core static file middleware    │
│ serves from wwwroot/images/services/   │
└────────────────────────────────────────┘
         │
         ▼
┌───────────────────────────┐
│ Image displays in browser │
└───────────────────────────┘
```

## Upload Code Flow

```csharp
[HttpPost]
public IActionResult CreateService(ServiceViewModel model, IFormFile? ImageFile)
{
    string? fileName = null;

    if (ImageFile != null)
    {
        // Step 1: Define folder path
        string uploadFolder = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot/images/services");

        // Step 2: Create folder if needed
        if (!Directory.Exists(uploadFolder))
            Directory.CreateDirectory(uploadFolder);

        // Step 3: Generate unique filename
        fileName = Guid.NewGuid().ToString() + 
                   Path.GetExtension(ImageFile.FileName);

        // Step 4: Create full file path
        string filePath = Path.Combine(uploadFolder, fileName);

        // Step 5: Save file to disk
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            ImageFile.CopyTo(stream);
        }
    }

    // Step 6: Save path to database
    Service service = new Service()
    {
        ServiceName = model.ServiceName,
        ServiceImage = fileName != null ? 
                      "/images/services/" + fileName : 
                      string.Empty,
        // ... other properties
    };

    _adminRepo.AddService(service);
    return RedirectToAction("Services");
}
```

## Display Code Flow

```html
<!-- ServicesByCategory.cshtml -->
@foreach (var item in Model)
{
    <div class="card">
        <!-- Step 1: Get path from database (in item.ServiceImage) -->
        
        <!-- Step 2: Use ternary to handle null/empty -->
        <img src="@(string.IsNullOrEmpty(item.ServiceImage) 
                    ? "~/images/services/placeholder.jpg" 
                    : item.ServiceImage)"
             class="card-img-top"
             style="height:200px; object-fit:cover;" />
        
        <!-- Step 3: Browser renders this as: -->
        <!-- <img src="/images/services/a1b2c3d4-e5f6-g7h8.jpg" /> -->
    </div>
}
```

## Error Handling & Fallback

```
Image Display Process:
         │
         ▼
    Is ServiceImage NULL?
         │
    ┌────┴────┐
   YES        NO
    │          │
    ▼          ▼
Display      Display
Placeholder  Database Path
/images/     /images/
services/    services/
placeholder  {guid}.jpg
.jpg         
    │          │
    └────┬─────┘
         │
         ▼
    ┌─────────────────────┐
    │ Browser requests    │
    │ image from server   │
    └─────────────────────┘
         │
    ┌────┴────┐
   404       200
   (Not      (Found)
   Found)    │
    │        ▼
    ▼    Display
 Show     Image
 Broken
 Image
 Icon
```

---

**Color Guide:**
- 🟦 Blue = Upload/Admin process
- 🟩 Green = Database
- 🟨 Yellow = View/Display
- 🟧 Orange = File System

**Status**: ✅ System Ready to Use
