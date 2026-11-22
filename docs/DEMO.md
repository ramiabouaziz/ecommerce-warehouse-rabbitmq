# Presentation and verification script

## Member 1 demonstration (standalone)

1. Explain the boundary: one customer app + SQL Server; the warehouse and broker belong to teammates. Open the homepage and catalogue; show search/filter, details, gallery and responsive layout.
2. Add an item as a guest, then sign in as demo@nova.local. Show the merged cart, saved address and mock payment notice. Place a success-card order and show the confirmation/receipt.
3. Keep order details open in one tab and `/Dev` in another. Apply Accepted, Packing, Shipped with a tracking reference, then Delivered. Show live changes and history. Explain that the simulator calls the real local handler, not RabbitMQ.
4. Open `/Dev/Outbox` and SSMS: messages are Pending, because the broker transport is not installed. Show order/payment/outbox rows and replay one incoming message to demonstrate duplicate-safe local handling.
5. Explain declined-payment retry and paid cancellation confirmation/refund. Briefly show the separation between payment and fulfilment status.

Do not describe the simulator as the complete system or claim the full PDF's distributed-messaging requirements have already been demonstrated.

## Full team demonstration after integration (PDF: 3–5 minutes)

Use a practiced flow: customer order/payment → actual RabbitMQ queues → warehouse dashboard → accept/ship → RabbitMQ → customer live update. Stop the warehouse, place another order, show the durable queue waiting, restart the warehouse, and show processing. Include one duplicate/retry/DLQ example as time permits. Have reports/export and the external AI API ready to show as the team grading scope requires.

## Explanation questions every member should answer

Why two databases? Why no direct HTTP between apps? What is in an OrderPlaced message? Why is Paid not the same as Accepted? What happens if the broker is offline? Why can a message be delivered twice? Where do inbox/outbox transactions begin and end? Which fields make checkout idempotent? Why can a real card processor not be rolled back by SQL? What authorizes an order-details request? How is warehouse stock reconciled with local reservations?

The professor's PDF gives significant weight to understanding and explaining the implementation. Review your assigned code, not just the screen sequence.
