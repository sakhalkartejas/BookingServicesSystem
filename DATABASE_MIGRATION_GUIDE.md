# 🔄 Database Update Guide - Existing Images Migration

## ✅ Folders Setup Complete

### Current Structure
```
wwwroot/
├── images/
│   ├── categories/       ← Empty (ready for new category images)
│   ├── services/         ← Contains 11 migrated images
│   ├── CategoryImages/   ← Keep (existing categories)
│   ├── ServiceImages/    ← Keep (existing services)
│   └── ProfileImages/    ← Keep (user profiles)
```

---

## 📊 Current Status

### ✅ File System Ready
- [x] `/images/categories/` folder created
- [x] `/images/services/` folder created
- [x] All images moved to `/images/services/`
- [x] Folder structure organized

### ⏳ Database Updates Needed
- [ ] Update Services table paths
- [ ] Update Categories table paths
- [ ] Test all image displays
- [ ] Verify no broken links

---

## 🔧 Database Migration Steps

### Step 1: Backup Database
```sql
-- CREATE BACKUP BEFORE RUNNING ANY UPDATES
BACKUP DATABASE [BookingServiceDB] TO DISK = N'E:\Backup\BookingServiceDB_before_image_migration.bak'
```

### Step 2: Update Service Images Paths

If your services have images in the old location, run this:

```sql
-- Update services that have images
UPDATE Services 
SET ServiceImage = CONCAT('/images/services/', SUBSTRING_INDEX(ServiceImage, '/', -1))
WHERE ServiceImage IS NOT NULL 
  AND ServiceImage != ''
  AND ServiceImage NOT LIKE '/images/services/%';
```

### Step 3: Update Category Images Paths

If your categories have images, run this:

```sql
-- Update categories that have images
UPDATE Categories 
SET CategoryImage = CONCAT('/images/categories/', SUBSTRING_INDEX(CategoryImage, '/', -1))
WHERE CategoryImage IS NOT NULL 
  AND CategoryImage != ''
  AND CategoryImage NOT LIKE '/images/categories/%';
```

### Step 4: Verify Updates

```sql
-- Check services images
SELECT TOP 10 ServiceId, ServiceName, ServiceImage FROM Services WHERE ServiceImage IS NOT NULL;

-- Check category images
SELECT TOP 10 CategoryId, CategoryName, CategoryImage FROM Categories WHERE CategoryImage IS NOT NULL;
```

---

## 📝 What Changed in Code

### ✅ AdminController.cs (Already Updated)
- `CreateService()` → saves to `/images/services/`
- `EditService()` → saves to `/images/services/`
- `CreateCategory()` → saves to `/images/categories/`
- `EditCategory()` → saves to `/images/categories/`

### ✅ Views (Already Updated)
- `ServicesByCategory.cshtml` → displays from database path

---

## 🧪 Testing Checklist

### After Database Migration

```
□ Navigate to Admin → Services
  ✓ All service thumbnails should display correctly
  
□ Navigate to Admin → Categories
  ✓ All category images should display correctly
  
□ Navigate to User → Services by Category
  ✓ All service images should display correctly
  
□ Upload a NEW service with image
  ✓ Verify it goes to /images/services/
  ✓ Verify database path is /images/services/guid.jpg
  
□ Upload a NEW category with image
  ✓ Verify it goes to /images/categories/
  ✓ Verify database path is /images/categories/guid.jpg
  
□ Edit existing service/category
  ✓ Replace image
  ✓ Verify new image displays correctly
```

---

## 🎯 Next Steps

### Immediate (Now)
1. ✅ Create folders - DONE
2. ✅ Move images - DONE
3. ⏳ **Update database paths** - REQUIRED

### Before Testing
- Run the SQL UPDATE statements above
- Verify no errors in database
- Check all images still display

### Testing Phase
- Follow testing checklist above
- Test with existing images
- Test with new uploads
- Test across all views

### After Verification
- Deploy to staging
- Final QA testing
- Deploy to production

---

## 📋 Database Update Example

### Before Migration
```
ServiceImage = 'slide1.jpg'
CategoryImage = 'about.jpg'
```

### After Migration
```
ServiceImage = '/images/services/slide1.jpg'
CategoryImage = '/images/categories/about.jpg'
```

---

## ⚠️ Important Notes

1. **Database Backup First** - Always backup before running SQL updates
2. **Test Thoroughly** - Test all image displays after updates
3. **Gradual Rollout** - Deploy to staging first, then production
4. **Fallback Ready** - Have rollback SQL ready if issues occur

---

## 🔙 Rollback Instructions (if needed)

If something goes wrong:

```sql
-- Revert paths to old format
UPDATE Services 
SET ServiceImage = SUBSTRING_INDEX(ServiceImage, '/', -1)
WHERE ServiceImage LIKE '/images/services/%';

UPDATE Categories 
SET CategoryImage = SUBSTRING_INDEX(CategoryImage, '/', -1)
WHERE CategoryImage LIKE '/images/categories/%';
```

Then restore from backup if needed.

---

## 📊 Migration Status

```
╔════════════════════════════════════════════╗
║   File System Status                       ║
├════════════════════════════════════════════┤
║  /images/categories/          ✅ Created   ║
║  /images/services/            ✅ Created   ║
║  Images moved                 ✅ Done      ║
║                                            ║
║  Database Update              ⏳ Pending   ║
║  Code Changes                 ✅ Done      ║
║  View Updates                 ✅ Done      ║
║                                            ║
║  OVERALL: 80% COMPLETE                    ║
╚════════════════════════════════════════════╝
```

---

## 🚀 Ready to Proceed?

Once you've:
1. ✅ Backed up your database
2. ✅ Run the SQL UPDATE statements
3. ✅ Verified updates in SQL

Then proceed to **TESTING_CHECKLIST.md**

---

**Status:** Folders Ready, Awaiting Database Migration
**Critical:** Backup database BEFORE running SQL updates
**Next:** Run the SQL migration queries above
