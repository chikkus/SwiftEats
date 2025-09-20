CREATE TABLE Outbox (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
    order_id BIGINT NOT NULL,
    event_type NVARCHAR(50) NOT NULL,
    payload NVARCHAR(MAX) NOT NULL,
    published BIT NOT NULL,
    created_at DATETIME2 NOT NULL,
    published_at DATETIME2 NULL,
    FOREIGN KEY (order_id) REFERENCES Orders(id)
);
