
locals {
  bedrock_model_id = "amazon.nova-micro-v1:0"
}

# Enable model access for Nova Micro in your account.
# This is the Terraform equivalent of clicking "Enable" in the
# Bedrock console under Model Access.
# resource "aws_bedrock_foundation_model_agreement" "nova_micro" {
#   model_id = local.bedrock_model_id
# }

# IAM policy that allows invoking the specific Bedrock model.
resource "aws_iam_policy" "bedrock_invoke_policy" {
  name        = "BedrockInvokeNovaPolicy"
  description = "Allows invoking Amazon Nova Micro via Bedrock"

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Effect   = "Allow"
        Action   = "bedrock:InvokeModel"
        Resource = "arn:aws:bedrock:eu-west-2::foundation-model/${local.bedrock_model_id}"
      }
    ]
  })
}

# Attach the policy to your existing Elastic Beanstalk instance profile role.
resource "aws_iam_role_policy_attachment" "eb_bedrock_attach" {
  role       = aws_iam_role.iam_role__instances.name
  policy_arn = aws_iam_policy.bedrock_invoke_policy.arn
}
