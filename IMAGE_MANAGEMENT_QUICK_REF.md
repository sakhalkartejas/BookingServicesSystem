# Quick Reference: Service & Category Image Management

## Folder Structure

```
wwwroot/
├── images/
│   ├── categories/          ← Category images go here
│   └── services/            ← Service images go here
```

## How Images Are Stored

### When Admin Creates/Edits a Service
1. Admin uploads image file (e.g., `plumbing.jpg`)
2. System generates unique name: `a1b2c3d4-e5f6-g7h8.jpg`
3. File saved to: `wwwroot/images/services/a1b2c3d4-e5f6-g7h8.jpg`
4. Database stores: `/images/services/a1b2c3d4-e5f6-g7h8.jpg`
5. View displays: User sees the image on ServicesByCategory page

### When Admin Creates/Edits a Category
1. Admin uploads image file (e.g., `plumbing.jpg`)
2. System generates unique name: `b2c3d4e5-f6g7-h8i9.jpg`
3. File saved to: `wwwroot/images/categories/b2c3d4e5-f6g7-h8i9.jpg`
4. Database stores: `/images/categories/b2c3d4e5-f6g7-h8i9.jpg`
5. View displays: User sees the image on Categories page

## Key Code Locations

| Component | File | Method |
|-----------|------|--------|
| Service Upload | AdminController.cs | CreateService (POST) |
| Service Edit | AdminController.cs | EditService (POST) |
| Category Upload | AdminController.cs | CreateCategory (POST) |
| Category Edit | AdminController.cs | EditCategory (POST) |
| Service Display | ServicesByCategory.cshtml | Image src binding |
| Admin List | Services.cshtml | Image display |

## Important Notes

✅ **Automatic Folder Creation**: Directories are created automatically if they don't exist
✅ **Unique Filenames**: GUID prevents filename conflicts
✅ **Full Path Storage**: Database stores complete path like `/images/services/guid.jpg`
✅ **Direct View Usage**: Views use paths directly from database

## If Migrating Old Data

Old structure: `/images/filename.jpg`
New structure: `/images/services/filename.jpg` or `/images/categories/filename.jpg`

Update database:
```sql
-- Services
UPDATE Services 
SET ServiceImage = CONCAT('/images/services/', SUBSTRING_INDEX(ServiceImage, '/', -1))

-- Categories
UPDATE Categories 
SET CategoryImage = CONCAT('/images/categories/', SUBSTRING_INDEX(CategoryImage, '/', -1))
```

## Troubleshooting

| Issue | Solution |
|-------|----------|
| Images not showing | Check browser console for 404, verify file exists in wwwroot/images/services/ |
| Images showing placeholder | Check if ServiceImage is NULL or empty in database |
| Upload fails | Ensure wwwroot folder exists and is writable |
| Old images broken | Run migration SQL to update database paths |

## Testing After Setup

```
1. Create new service with image
   ✓ Check wwwroot/images/services/ for file
   ✓ Check database path value
   ✓ Verify image displays on ServicesByCategory

2. Create new category with image
   ✓ Check wwwroot/images/categories/ for file
   ✓ Check database path value
   ✓ Verify image displays on Categories page

3. Edit existing service image
   ✓ New file created in wwwroot/images/services/
   ✓ Database path updated
   ✓ Old file can be manually deleted

4. View displays
   ✓ ServicesByCategory shows service images
   ✓ Admin Services list shows service images
   ✓ Categories page shows category images
```

---

**Status**: ✅ Implemented & Ready
**Build**: ✅ Successful
