CREATE TABLE Payments (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
    order_id BIGINT NOT NULL UNIQUE,
    amount DECIMAL(18,2) NOT NULL,
    currency NVARCHAR(10) NOT NULL,
    payment_method NVARCHAR(30) NOT NULL,
    status NVARCHAR(30) NOT NULL,
    external_ref NVARCHAR(100) NULL,
    failure_code NVARCHAR(50) NULL,
    failure_message NVARCHAR(255) NULL,
    created_at DATETIME2 NOT NULL,
    updated_at DATETIME2 NULL,
    FOREIGN KEY (order_id) REFERENCES Orders(id)
);
