namespace RainShineStore.Catalog.Api.Services
{
    public static class CatalogEmbeddingMath
    {
        public static double CosineDistance(float[] left, float[] right)
        {
            if (left == null || right == null || left.Length == 0 || right.Length == 0 || left.Length != right.Length)
            {
                return double.MaxValue;
            }

            double dot = 0;
            double leftMagnitude = 0;
            double rightMagnitude = 0;

            for (var i = 0; i < left.Length; i++)
            {
                dot += left[i] * right[i];
                leftMagnitude += left[i] * left[i];
                rightMagnitude += right[i] * right[i];
            }

            if (leftMagnitude == 0 || rightMagnitude == 0)
            {
                return double.MaxValue;
            }

            return 1d - (dot / (Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude)));
        }
    }
}
