/*
    OCPS Smart Availability migration
    Run against the restored OCPS_DB database before deploying this version.
    Snacks are AllDay; Beverages, Desserts, Combos and Healthy Food are removed from ordering.
*/
IF COL_LENGTH('dbo.FoodItem','AvailabilityType') IS NULL
BEGIN
    ALTER TABLE dbo.FoodItem
        ADD AvailabilityType VARCHAR(20) NOT NULL
            CONSTRAINT DF_FoodItem_AvailabilityType DEFAULT('CategoryTiming') WITH VALUES;


END
GO

IF COL_LENGTH('dbo.Category','IsEnabled') IS NULL
BEGIN
    ALTER TABLE dbo.Category
        ADD IsEnabled BIT NOT NULL
            CONSTRAINT DF_Category_IsEnabled DEFAULT(1) WITH VALUES;
END
GO

-- Snacks are available throughout canteen operating hours.
UPDATE f
SET AvailabilityType='AllDay'
FROM dbo.FoodItem f
INNER JOIN dbo.Category c ON c.CategoryId=f.CategoryId
WHERE LOWER(LTRIM(RTRIM(c.CategoryName)))='snacks';

-- Hide the removed collections and any legacy categories from employee ordering.
UPDATE f
SET IsAvailable=0
FROM dbo.FoodItem f
LEFT JOIN dbo.Category c ON c.CategoryId=f.CategoryId
WHERE LOWER(LTRIM(RTRIM(ISNULL(f.Collection,'')))) IN ('beverages','desserts','healthy','combos')
   OR LOWER(LTRIM(RTRIM(ISNULL(c.CategoryName,'')))) IN
      ('beverages','desserts','healthy','healthy food','combos','special combos');

UPDATE c
SET IsEnabled=0
FROM dbo.Category c
WHERE LOWER(LTRIM(RTRIM(c.CategoryName))) IN
      ('beverages','desserts','healthy','healthy food','combos','special combos');
GO

/* Confirm the new settings. */
SELECT f.FoodId, f.FoodName, c.CategoryName, f.AvailabilityType, f.IsAvailable,
       c.StartTime, c.EndTime, c.IsEnabled
FROM dbo.FoodItem f
JOIN dbo.Category c ON c.CategoryId=f.CategoryId
ORDER BY c.StartTime, f.FoodName;
GO
