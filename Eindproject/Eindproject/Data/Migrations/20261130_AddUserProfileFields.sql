ALTER TABLE users ADD first_name nvarchar(100) NOT NULL CONSTRAINT DF_users_first_name DEFAULT ('');
ALTER TABLE users ADD last_name nvarchar(100) NOT NULL CONSTRAINT DF_users_last_name DEFAULT ('');
ALTER TABLE users ADD phone nvarchar(50) NOT NULL CONSTRAINT DF_users_phone DEFAULT ('');
ALTER TABLE users ADD city nvarchar(100) NOT NULL CONSTRAINT DF_users_city DEFAULT ('');
ALTER TABLE users ADD bio nvarchar(1000) NOT NULL CONSTRAINT DF_users_bio DEFAULT ('');

UPDATE users
SET first_name = CASE
		WHEN CHARINDEX(' ', LTRIM(RTRIM(username))) > 0
		THEN LEFT(LTRIM(RTRIM(username)), CHARINDEX(' ', LTRIM(RTRIM(username))) - 1)
		ELSE LTRIM(RTRIM(username))
	END,
	last_name = CASE
		WHEN CHARINDEX(' ', LTRIM(RTRIM(username))) > 0
		THEN SUBSTRING(LTRIM(RTRIM(username)), CHARINDEX(' ', LTRIM(RTRIM(username))) + 1, 100)
		ELSE ''
	END,
	phone = '',
	city = '',
	bio = '';
