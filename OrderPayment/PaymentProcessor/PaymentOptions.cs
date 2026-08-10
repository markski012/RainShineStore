namespace RainShineStore.PaymentProcessor
{
    public class PaymentOptions
    {
        public bool PaymentSucceeded { get; set; }
        public bool UseStripe { get; set; } = true;
    }
}
