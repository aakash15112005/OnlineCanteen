# Smart availability database update

1. Restore the supplied `OCPS_DB.bak` in SQL Server Management Studio as `OCPS_DB`.
2. Open `SmartAvailability_Update.sql` and execute it while `OCPS_DB` is selected.
3. Verify the final SELECT output.

The migration adds:
- `FoodItem.AvailabilityType` (`AllDay` or `CategoryTiming`), defaulting existing items to `CategoryTiming`.
- `Category.IsEnabled`, defaulting categories to enabled.

On the first migration only, beverage collection items and common drinks (Tea, Coffee, Cold Drink, Water Bottle, etc.) are marked `AllDay`. Existing meal items remain `CategoryTiming`. You can change any item later from Admin > Food Items.

`AllDay` items bypass category hours but still respect `FoodItem.IsAvailable`. `CategoryTiming` items require the category to be enabled and the current IST time to be within `StartTime` inclusive and `EndTime` exclusive.
