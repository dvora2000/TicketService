api:
 /api/ticket-events

diagram
  crm-> api -> outbox-> publisher -> rabbitMQ -> worker -> db 


description flow:
Crm post msg to api. 
Api checks: if data not valid response 400. 
Api checks if eventId exist in Outbox table. if not then inset into Outbox status = pending. if fail response 503. else response 202 code
Publisher runs evety few seconds and send all pending records in outbox to rabbitMQ if success status change to completed. if fail it will send next time.
Worker consumes msg. and in tranzaction it checks type (Created or StatusChanged) and save into DB (before Save it checks if Event.eventId not exist(Idempotency)).
then insert to EventTable and insert to Ticket if create or update Ticket.status if changeStatus.
Worker ack rabbit. 
If acks fail. next time check Event.eventId avoids duplicate.
Worker fails to process  msg again and again. msg moves to Dead Letter Queue.
 logs: id includes eventId ticketId and information . each transition between stages is writen to log. logs are collected in ELK.
 

DB
Ticket  table
   PK  ticketId
    customerId
    status    
    subject
    UpdatedAt

Event table
    PK eventId
     ticketId

Outbox table
  PK eventId
   msg
   status

   2
select *  from Tickets
where CustomerId = :x
order by UpdatedAt desc
fetch first 10 rows only;   


אינדקס עבור CustomerId
כי סביר להניח שלעיתים קרובות ירצו לשלוף על פיו.


3
3.1:
 בהנחה והטבלה בקוד היא הטבלה ששומרת את הפניות מ
CRM.(במבנה שאני הצעתי outbox )
 חסר לי פה פרטי פניה + סטטוס.
צריך להוסיף בדיקה אם  השליחה ל
rabbitMQ
הצליחה.
ובהתאם לכך לעדכן את הסטטוס בטבלת EVENT



