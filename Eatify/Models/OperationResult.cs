namespace Eatify.Models
{
    public class OperationResult
    {
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }
        public int ? Id {get;set;}
    }
}
