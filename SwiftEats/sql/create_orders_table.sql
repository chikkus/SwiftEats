CREATE TABLE Orders (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
    customer_id BIGINT NOT NULL,
    status NVARCHAR(50) NOT NULL,
    total_amount DECIMAL(18,2) NOT NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NULL
);
