CREATE TABLE PaymentOutbox (
    id BIGINT IDENTITY(1,1) PRIMARY KEY,
    payment_id BIGINT NOT NULL,
    order_id BIGINT NOT NULL,
    event_type NVARCHAR(50) NOT NULL,
    payload NVARCHAR(MAX) NOT NULL,
    published BIT NOT NULL,
    created_at DATETIME2 NOT NULL,
    published_at DATETIME2 NULL,
    FOREIGN KEY (payment_id) REFERENCES Payments(id),
    FOREIGN KEY (order_id) REFERENCES Orders(id)
);

CREATE INDEX IX_PaymentOutbox_Published_CreatedAt ON PaymentOutbox(published, created_at);
