-- Wolverine PostgreSQL 数据库种子数据导入脚本

-- 创建产品数据
INSERT INTO "Products" ("Name", "Price", "Category") VALUES
('Laptop Pro', 1299.99, 'Electronics'),
('Desktop PC', 1299.99, 'Electronics'),
('27" Monitor', 129.99, 'Electronics'),
('Notebook', 9.99, 'Electronics'),
('Coffee Mug', 14.99, 'Home'),
('Desk Lamp', 49.99, 'Home'),
('Backpack', 79.99, 'Home'),
('Gift Card', 29.99, 'Home'),
('Mouse', 49.99, 'Electronics'),
('Keyboard', 99.99, 'Electronics');

-- 创建客户数据
INSERT INTO "Customers" ("Id", "Name", "Address") VALUES
('11111111-1111-1111', 'John Doe', '123 Main St, Anytown, USA'),
('11111122-2222-2222', 'Jane Smith', '456 Oak St, Anytown, USA'),
('22222233-3333-3333', 'Alice Johnson', '789 Elm St, Anytown, USA'),
('33333344-4444-4444', 'Bob Williams', '321 Pine St, Anytown, USA');

-- 创建订单数据
INSERT INTO "Orders" ("Id", "CustomerId", "TotalAmount", "OrderDate", "Status", "CreatedAt", "UpdatedAt", "CustomerNote") VALUES
('22222222-3333', '11111111-1111', 129.99, '2023-12-01', 'Completed', '2023-12-01', '2023-12-01', 'Delivered to front door.'),
('33333344-4444', '22222222-2222', 299.98, '2023-12-02', 'Processing', '2023-12-02', '2023-12-02', 'Processing - Please handle with care.'),
('44444455-5555', '33333333-3333', 169.99, '2023-12-03', 'Pending', '2023-12-03', '2023-12-03', null);

-- 创建订单项数据
INSERT INTO "OrderItems" ("Id", "OrderId", "ProductId", "Quantity", "UnitPrice") VALUES
('1', '1', '11111111-1111', 2, 99.99),
('2', '1', '22222222-2222', 1, 129.99),
('3', '1', '33333333-3333', 3, 79.99),
('4', '1', '444444-4444', 2, 49.99);

-- 更新产品数量
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Laptop Pro';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Desktop PC';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = '27" Monitor';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Notebook';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Coffee Mug';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Desk Lamp';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Backpack';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Gift Card';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Mouse';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Keyboard';
UPDATE "Products" SET "UnitsInStock" = 100 WHERE "Name" = 'Monitor';

-- 更新订单总金额
UPDATE "Orders" SET "TotalAmount" = (
    (SELECT SUM(oi.Quantity * oi.UnitPrice)
    FROM "OrderItems" items
    WHERE "OrderId" = o."Id"
    GROUP BY o."Id"
) WHERE "Status" = 0;

-- 设置客户备注
UPDATE "Orders" SET "CustomerNote" = CASE "CustomerNote"
    WHEN "CustomerNote" IS NULL THEN 'No special requirements'
    WHEN "CustomerNote" IS NOT NULL THEN CustomerNote
    ELSE CustomerNote
END;

-- 设置订单处理中订单（今天）
UPDATE "Orders" SET "Status" = 2, "DaysToProcess" = 2 WHERE "OrderDate" = '2023-12-01';
UPDATE "Orders" SET "Status" = 2, "DaysToProcess" = 2 WHERE "OrderDate" = '2023-12-02';
UPDATE "Orders" SET "Status" = 2, "DaysToProcess" = 2 WHERE "OrderDate" = '2023-12-03';

-- 设置订单处理中订单（3天前）
UPDATE "Orders" SET "Status" = 3, "DaysToProcess" = 1 WHERE "OrderDate" = '2023-12-04';
UPDATE "Orders" SET "Status" = 3, "DaysToProcess" = 1 WHERE "OrderDate" = '2023-12-05';

-- 设置订单处理中订单（2天前）
UPDATE "Orders" SET "Status" = 3, "DaysToProcess" = 1 WHERE "OrderDate" = '2023-12-06';

-- 设置订单处理中订单（1天前）
UPDATE "Orders" SET "Status" = 3, "DaysToProcess" = 1 WHERE "OrderDate" = '2023-12-07';

-- 设置订单处理中订单（今天）
UPDATE "Orders" SET "Status" = 3, "DaysToProcess" = 0 WHERE "OrderDate" = '2023-12-08';

-- 设置取消订单（今天）
UPDATE "Orders" SET "Status" = 4, "CustomerNote" = 'Customer requested cancellation via API', "UpdatedAt" = '2023-12-08', "DaysToProcess" = null WHERE "Id" = '44444455-5555';

-- 更新处理中的订单为已完成
UPDATE "Orders" SET "Status" = 5, "UpdatedAt" = '2023-12-08', "DaysToProcess" = null WHERE "Status" = 3;

-- 更新取消订单（3天前）为已完成
UPDATE "Orders" SET "Status" = 5, "UpdatedAt" = '2023-12-05', "DaysToProcess" = null WHERE "Status" = 4 AND "OrderDate" = '2023-12-05';

-- 更新处理中的订单为已完成
UPDATE "Orders" SET "Status" = 5, "UpdatedAt" = '2023-12-06', "DaysToProcess" = null WHERE "Status" = 3 AND "OrderDate" = '2023-12-06';

-- 更新处理中的订单为已完成
UPDATE "Orders" SET "Status" = 5, "UpdatedAt" = '2023-12-07', "DaysToProcess" = null WHERE "Status" = 3 AND "OrderDate" = '2023-12-07';

-- 更新处理中的订单为已完成
UPDATE "Orders" SET "Status" = 5, "UpdatedAt" = '2023-12-08', "DaysToProcess" = null WHERE "Status" = 3 AND "OrderDate" = '2023-12-08';

-- 更新处理中的订单为已完成
UPDATE "Orders" SET "Status" = 5, "UpdatedAt" = '2023-12-07', "DaysToProcess" = null WHERE "PostgreSQL and "Status" = 3 AND "OrderDate" = '2023-12-07' AND "Status" = 3;

-- 更新处理中的订单为已完成
UPDATE "Orders" SET "Status" = 5, "UpdatedAt" = '2023-12-08', "DaysToProcess" = null WHERE "PostgreSQL and "Status" = 3 AND "OrderDate" = '2023-12-08' AND "Status" = 3;