using PaleyEngine;

namespace Tests;

public sealed class BitVectorOperationsTests
{
    [Fact]
    public void And_KnownValues_ShouldProduceExpectedResult()
    {
        byte[] left =
        [
            0b_11110000,
            0b_10101010
        ];

        byte[] right =
        [
            0b_11001100,
            0b_11110000
        ];

        BitVectorOperations.And(left, right);

        Assert.Equal(
        [
            (byte)0b_11000000,
            (byte)0b_10100000
        ], left);
    }

    [Fact]
    public void Or_KnownValues_ShouldProduceExpectedResult()
    {
        byte[] left =
        [
            0b_11110000,
            0b_10101010
        ];

        byte[] right =
        [
            0b_11001100,
            0b_11110000
        ];

        BitVectorOperations.Or(left, right);

        Assert.Equal(
        [
            (byte)0b_11111100,
            (byte)0b_11111010
        ], left);
    }

    [Fact]
    public void AndNot_KnownValues_ShouldProduceExpectedResult()
    {
        byte[] left =
        [
            0b_11110000,
            0b_10101010
        ];

        byte[] right =
        [
            0b_11001100,
            0b_11110000
        ];

        BitVectorOperations.Not(left, right);

        Assert.Equal(
        [
            (byte)0b_00110000,
            (byte)0b_00001010
        ], left);
    }

    [Fact]
    public void And_EmptyVectors_ShouldNotThrow()
    {
        byte[] left = [];
        byte[] right = [];

        BitVectorOperations.And(left, right);

        Assert.Empty(left);
    }

    [Fact]
    public void Or_EmptyVectors_ShouldNotThrow()
    {
        byte[] left = [];
        byte[] right = [];

        BitVectorOperations.Or(left, right);

        Assert.Empty(left);
    }

    [Fact]
    public void AndNot_EmptyVectors_ShouldNotThrow()
    {
        byte[] left = [];
        byte[] right = [];

        BitVectorOperations.Not(left, right);

        Assert.Empty(left);
    }

    [Fact]
    public void And_LengthMismatch_ShouldThrow()
    {
        Assert.Throws<PaleyEngineException>(() => BitVectorOperations.And(
            new byte[10],
            new byte[11]));
    }

    [Fact]
    public void Or_LengthMismatch_ShouldThrow()
    {
        Assert.Throws<PaleyEngineException>(() => BitVectorOperations.Or(
            new byte[10],
            new byte[11]));
    }

    [Fact]
    public void Not_LengthMismatch_ShouldThrow()
    {
        Assert.Throws<PaleyEngineException>(() => BitVectorOperations.Not(
            new byte[10],
            new byte[11]));
    }

    [Theory]

    // Byte processing only
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]

    // Exact ulong boundaries
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(24)]

    // Ulong + byte tail
    [InlineData(9)]
    [InlineData(15)]
    [InlineData(17)]
    [InlineData(25)]
    [InlineData(31)]

    // Exact AVX boundaries
    [InlineData(32)]
    [InlineData(64)]
    [InlineData(96)]
    [InlineData(128)]

    // AVX + scalar tail
    [InlineData(33)]
    [InlineData(63)]
    [InlineData(65)]
    [InlineData(97)]
    [InlineData(127)]
    [InlineData(129)]

    // Larger realistic sizes
    [InlineData(1000)]
    [InlineData(4096)]
    [InlineData(10000)]
    public void And_ShouldMatchReferenceImplementation(int length)
    {
        VerifyAgainstReference(
            length,
            static (a, b) => (byte)(a & b),
            BitVectorOperations.And);
    }

    [Theory]

    // Byte processing only
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]

    // Exact ulong boundaries
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(24)]

    // Ulong + byte tail
    [InlineData(9)]
    [InlineData(15)]
    [InlineData(17)]
    [InlineData(25)]
    [InlineData(31)]

    // Exact AVX boundaries
    [InlineData(32)]
    [InlineData(64)]
    [InlineData(96)]
    [InlineData(128)]

    // AVX + scalar tail
    [InlineData(33)]
    [InlineData(63)]
    [InlineData(65)]
    [InlineData(97)]
    [InlineData(127)]
    [InlineData(129)]

    // Larger realistic sizes
    [InlineData(1000)]
    [InlineData(4096)]
    [InlineData(10000)]
    public void Or_ShouldMatchReferenceImplementation(int length)
    {
        VerifyAgainstReference(
            length,
            static (a, b) => (byte)(a | b),
            BitVectorOperations.Or);
    }

    [Theory]

    // Byte processing only
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]

    // Exact ulong boundaries
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(24)]

    // Ulong + byte tail
    [InlineData(9)]
    [InlineData(15)]
    [InlineData(17)]
    [InlineData(25)]
    [InlineData(31)]

    // Exact AVX boundaries
    [InlineData(32)]
    [InlineData(64)]
    [InlineData(96)]
    [InlineData(128)]

    // AVX + scalar tail
    [InlineData(33)]
    [InlineData(63)]
    [InlineData(65)]
    [InlineData(97)]
    [InlineData(127)]
    [InlineData(129)]

    // Larger realistic sizes
    [InlineData(1000)]
    [InlineData(4096)]
    [InlineData(10000)]
    public void Not_ShouldMatchReferenceImplementation(int length)
    {
        VerifyAgainstReference(
            length,
            static (a, b) => (byte)(a & ~b),
            BitVectorOperations.Not);
    }

    [Fact]
    public void And_RandomData_ShouldMatchReference()
    {
        VerifyRandomOperation(
            static (a, b) => (byte)(a & b),
            BitVectorOperations.And);
    }

    [Fact]
    public void Or_RandomData_ShouldMatchReference()
    {
        VerifyRandomOperation(
            static (a, b) => (byte)(a | b),
            BitVectorOperations.Or);
    }

    [Fact]
    public void AndNot_RandomData_ShouldMatchReference()
    {
        VerifyRandomOperation(
            static (a, b) => (byte)(a & ~b),
            BitVectorOperations.Not);
    }

    private static void VerifyRandomOperation(
        Func<byte, byte, byte> expectedOperation,
        Action<byte[], byte[]> actualOperation)
    {
        var random = new Random(42);

        for (int iteration = 0; iteration < 1000; iteration++)
        {
            int length = random.Next(1, 5000);

            byte[] left = new byte[length];
            byte[] right = new byte[length];

            random.NextBytes(left);
            random.NextBytes(right);

            byte[] expected = new byte[length];

            for (int i = 0; i < length; i++)
            {
                expected[i] =
                    expectedOperation(left[i], right[i]);
            }

            actualOperation(left, right);

            Assert.Equal(expected, left);
        }
    }

    private static void VerifyAgainstReference(
        int length,
        Func<byte, byte, byte> expectedOperation,
        Action<byte[], byte[]> actualOperation)
    {
        var random = new Random(length);

        byte[] left = new byte[length];
        byte[] right = new byte[length];

        random.NextBytes(left);
        random.NextBytes(right);

        byte[] expected = new byte[length];

        for (int i = 0; i < length; i++)
        {
            expected[i] =
                expectedOperation(left[i], right[i]);
        }

        actualOperation(left, right);

        Assert.Equal(expected, left);
    }
}