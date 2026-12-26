CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
) CHARACTER SET=utf8mb4;

START TRANSACTION;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    ALTER DATABASE CHARACTER SET utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE TABLE `Admins` (
        `admin_id` int NOT NULL AUTO_INCREMENT,
        `username` varchar(50) CHARACTER SET utf8mb4 NOT NULL,
        `password_hash` varchar(255) CHARACTER SET utf8mb4 NOT NULL,
        CONSTRAINT `PK_Admins` PRIMARY KEY (`admin_id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE TABLE `Components` (
        `component_id` int NOT NULL AUTO_INCREMENT,
        `name` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
        `description` text CHARACTER SET utf8mb4 NOT NULL,
        `function_description` text CHARACTER SET utf8mb4 NOT NULL,
        CONSTRAINT `PK_Components` PRIMARY KEY (`component_id`)
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE TABLE `Questions` (
        `question_id` int NOT NULL AUTO_INCREMENT,
        `component_id` int NOT NULL,
        `question_text` text CHARACTER SET utf8mb4 NOT NULL,
        `content_version` int NOT NULL DEFAULT 1,
        CONSTRAINT `PK_Questions` PRIMARY KEY (`question_id`),
        CONSTRAINT `FK_Questions_Components_component_id` FOREIGN KEY (`component_id`) REFERENCES `Components` (`component_id`) ON DELETE CASCADE
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE TABLE `Options` (
        `option_id` int NOT NULL AUTO_INCREMENT,
        `question_id` int NOT NULL,
        `option_text` text CHARACTER SET utf8mb4 NOT NULL,
        `is_correct` tinyint(1) NOT NULL,
        CONSTRAINT `PK_Options` PRIMARY KEY (`option_id`),
        CONSTRAINT `FK_Options_Questions_question_id` FOREIGN KEY (`question_id`) REFERENCES `Questions` (`question_id`) ON DELETE CASCADE
    ) CHARACTER SET=utf8mb4;

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_Admins_username` ON `Admins` (`username`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_Components_name` ON `Components` (`name`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE INDEX `IX_Options_question_id` ON `Options` (`question_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    CREATE UNIQUE INDEX `IX_Questions_component_id` ON `Questions` (`component_id`);

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

DROP PROCEDURE IF EXISTS MigrationsScript;
DELIMITER //
CREATE PROCEDURE MigrationsScript()
BEGIN
    IF NOT EXISTS(SELECT 1 FROM `__EFMigrationsHistory` WHERE `MigrationId` = '20261223195848_InitialCreate') THEN

    INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
    VALUES ('20261223195848_InitialCreate', '8.0.11');

    END IF;
END //
DELIMITER ;
CALL MigrationsScript();
DROP PROCEDURE MigrationsScript;

COMMIT;

