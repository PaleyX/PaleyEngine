namespace RegressionTests;

public sealed record AttributeSelection(
    string AttributeName,
    params string[] Values);
