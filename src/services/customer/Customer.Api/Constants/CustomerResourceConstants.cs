namespace Customer.Api.Constants;

// Customer context'ine ozel hata kodu sabitleri (Result pattern: Code sabittir).
public static class CustomerResourceConstants
{
    public static readonly string INVALID_OPERATION_ERROR = "COMMON_MESSAGE_INVALID_OPERATION_ERROR";
    public static readonly string INVALID_VALUE = "COMMON_MESSAGE_INVALID_VALUE";
    public static readonly string VALUE_IS_REQUIRED = "COMMON_MESSAGE_VALUE_IS_REQUIRED";
    public static readonly string RECORD_NOT_FOUND = "COMMON_MESSAGE_RECORD_NOT_FOUND";

    // 031: adres dizini (Country/StateProvince) guard'ları.
    public static readonly string COUNTRY_NAME_REQUIRED = "CUSTOMER_COUNTRY_NAME_REQUIRED";
    public static readonly string STATE_NAME_REQUIRED = "CUSTOMER_STATE_NAME_REQUIRED";
}