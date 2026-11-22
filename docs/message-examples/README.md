# Message examples

These are complete JSON shape examples. OrderPlaced/PaymentResult share an example order and amount. OrderCancelled describes an alternative unpaid-cancellation branch, not a command to cancel the shipped example. Product/stock examples use the included catalogue's stable IDs. Do not publish all files as a chronological scenario. Replace example identifiers with actual entities, keep message IDs stable for retries, and coordinate monotonically increasing aggregate sequences. These files alone do not configure RabbitMQ.
