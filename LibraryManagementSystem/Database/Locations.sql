USE LibraryManagementDB;
GO

IF OBJECT_ID('dbo.Cities', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cities
    (
        CityId   INT IDENTITY(1,1) PRIMARY KEY,
        StateId  INT NOT NULL,
        CityName VARCHAR(100) NOT NULL
    );
END;
GO

IF OBJECT_ID('dbo.States', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.States
    (
        StateId   INT IDENTITY(1,1) PRIMARY KEY,
        StateName VARCHAR(100) NOT NULL UNIQUE
    );
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Cities_States')
BEGIN
    ALTER TABLE dbo.Cities
    ADD CONSTRAINT FK_Cities_States
        FOREIGN KEY (StateId) REFERENCES dbo.States(StateId);
END;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UQ_State_City' AND object_id = OBJECT_ID('dbo.Cities'))
BEGIN
    ALTER TABLE dbo.Cities
    ADD CONSTRAINT UQ_State_City UNIQUE (StateId, CityName);
END;
GO

MERGE dbo.States AS target
USING (VALUES
    ('Tamil Nadu'),
    ('Kerala'),
    ('Karnataka'),
    ('Telangana'),
    ('Andhra Pradesh')
) AS source (StateName)
ON target.StateName = source.StateName
WHEN NOT MATCHED THEN
    INSERT (StateName) VALUES (source.StateName);
GO

MERGE dbo.Cities AS target
USING (
    SELECT s.StateId, v.CityName
    FROM dbo.States s
    CROSS APPLY (VALUES
        ('Tamil Nadu', 'Chennai'),
        ('Tamil Nadu', 'Coimbatore'),
        ('Tamil Nadu', 'Madurai'),
        ('Tamil Nadu', 'Salem'),
        ('Tamil Nadu', 'Tiruchirappalli'),
        ('Tamil Nadu', 'Erode'),
        ('Kerala', 'Kochi'),
        ('Kerala', 'Thiruvananthapuram'),
        ('Kerala', 'Kozhikode'),
        ('Kerala', 'Thrissur'),
        ('Karnataka', 'Bengaluru'),
        ('Karnataka', 'Mysuru'),
        ('Karnataka', 'Mangaluru'),
        ('Karnataka', 'Hubballi'),
        ('Telangana', 'Hyderabad'),
        ('Telangana', 'Warangal'),
        ('Telangana', 'Nizamabad'),
        ('Andhra Pradesh', 'Visakhapatnam'),
        ('Andhra Pradesh', 'Vijayawada'),
        ('Andhra Pradesh', 'Guntur')
    ) v(StateName, CityName)
    WHERE v.StateName = s.StateName
) AS source (StateId, CityName)
ON target.StateId = source.StateId AND target.CityName = source.CityName
WHEN NOT MATCHED THEN
    INSERT (StateId, CityName) VALUES (source.StateId, source.CityName);
GO