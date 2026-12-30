-- RoboNET order tables.
-- Run against the `robo_net` database after `store.sql` (or the existing catalog).

USE robo_net;

CREATE TABLE IF NOT EXISTS `orders` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `OrderNumber` varchar(30) NOT NULL,
  `CustomerName` varchar(120) NOT NULL,
  `Email` varchar(150) NOT NULL,
  `Phone` varchar(30) NOT NULL,
  `PhoneVerified` tinyint(1) NOT NULL DEFAULT 0,
  `AddressLine1` varchar(200) NOT NULL,
  `AddressLine2` varchar(200) NULL,
  `City` varchar(100) NOT NULL,
  `State` varchar(100) NOT NULL,
  `PostalCode` varchar(20) NOT NULL,
  `PaymentMethod` varchar(40) NOT NULL DEFAULT 'Cash on Delivery',
  `Subtotal` decimal(10,2) NOT NULL,
  `Total` decimal(10,2) NOT NULL,
  `Status` varchar(20) NOT NULL DEFAULT 'Pending',
  `CreatedAt` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`Id`),
  UNIQUE KEY `UQ_orders_OrderNumber` (`OrderNumber`),
  KEY `IX_orders_CreatedAt` (`CreatedAt`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `order_item` (
  `Id` int NOT NULL AUTO_INCREMENT,
  `OrderId` int NOT NULL,
  `ProductId` int NULL,
  `ProductName` varchar(150) NOT NULL,
  `Sku` varchar(40) NOT NULL,
  `UnitPrice` decimal(10,2) NOT NULL,
  `Quantity` int NOT NULL,
  `LineTotal` decimal(10,2) NOT NULL,
  PRIMARY KEY (`Id`),
  KEY `IX_order_item_OrderId` (`OrderId`),
  KEY `IX_order_item_ProductId` (`ProductId`),
  CONSTRAINT `FK_order_item_orders` FOREIGN KEY (`OrderId`) REFERENCES `orders` (`Id`) ON DELETE CASCADE,
  CONSTRAINT `FK_order_item_product` FOREIGN KEY (`ProductId`) REFERENCES `product` (`Id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
