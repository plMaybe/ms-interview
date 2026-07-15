using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Net.Http;
using System.Net.Mail;

public class OrderService
{
    public void PlaceOrder(int userId, List<int> productIds, string customerType, string paymentType, string email)
    {
        if (userId <= 0) throw new Exception("Invalid user");

        if (productIds == null || productIds.Count == 0)  throw new Exception("No products");

        var connectionString = "Server=localhost;Database=Shop;User Id=sa;Password=Password123;";
        var db = new SqlConnection(connectionString);
        db.Open();

        var transaction = db.BeginTransaction();

        try
        {
            decimal total = 0;

            foreach (var productId in productIds)
            {
                var command = new SqlCommand(
                    "SELECT Price FROM Products WHERE Id = " + productId,
                    db,
                    transaction);

                total += (decimal)command.ExecuteScalar();
            }

            if (customerType == "VIP")
                total *= 0.8m;
            else if (customerType == "Employee")
                total *= 0.5m;

            var insertOrderCommand = new SqlCommand(
                "INSERT INTO Orders(UserId, Total, CreatedAt) VALUES(" +
                userId + ", " +
                total.ToString().Replace(",", ".") + ", '" +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "')",
                db,
                transaction);

            insertOrderCommand.ExecuteNonQuery();

            var getOrderIdCommand = new SqlCommand("SELECT MAX(Id) FROM Orders", db, transaction);

            var orderId = (int)getOrderIdCommand.ExecuteScalar();

            foreach (var productId in productIds)
            {
                var insertItemCommand = new SqlCommand(
                    "INSERT INTO OrderItems(OrderId, ProductId) VALUES(" +
                    orderId + ", " + productId + ")",
                    db,
                    transaction);

                insertItemCommand.ExecuteNonQuery();
            }

            if (paymentType == "Card")
            {
                var httpClient = new HttpClient();

                var response = httpClient
                    .PostAsync("https://payments.example.com/pay?orderId=" + orderId + "&amount=" + total, null)
                    .Result;

                if (!response.IsSuccessStatusCode)
                    throw new Exception("Payment failed");
            }

            var smtp = new SmtpClient("smtp.example.com");

            smtp.Send(
                "shop@example.com",
                email,
                "Order confirmation",
                "Your order has been placed.");

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
        finally
        {
            db.Close();
        }
    }
}
