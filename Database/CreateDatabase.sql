/* ============================================================
   Staybnb - Step 1: create the (empty) database.
   Run this in SSMS connected to your SQL Server instance.
   SAFE: it only creates StaybnbDb if it does not exist.
   It never drops or deletes anything.
   ============================================================ */
IF DB_ID(N'StaybnbDb') IS NULL
BEGIN
    CREATE DATABASE [StaybnbDb];
    PRINT 'StaybnbDb created.';
END
ELSE
    PRINT 'StaybnbDb already exists - nothing was changed.';
GO
