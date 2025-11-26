USE [FS25_Group3_Project]
GO

SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Payment](
	[PaymentId] [int] IDENTITY(1,1) NOT NULL,
	[BillId] [int] NOT NULL,
	[UserId] [nvarchar](450) NULL,
	[MethodOfPayment] [nvarchar](max) NULL,
	[AmountPaid] [decimal](18, 2) NOT NULL,
	[PaymentDate] [datetime2](7) NULL,
	[TransactionReference] [nvarchar](max) NULL,
	[PaymentStatus] [nvarchar](max) NULL,
	[Provider] [int] NOT NULL,
	[Currency] [nvarchar](10) NOT NULL,
	[ExternalPaymentId] [nvarchar](200) NULL,
	[CreatedAt] [datetime2](7) NOT NULL,
	[UpdatedAt] [datetime2](7) NULL,
 CONSTRAINT [PK_Payment] PRIMARY KEY CLUSTERED 
(
	[PaymentId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO

ALTER TABLE [dbo].[Payment] ADD  DEFAULT ((1)) FOR [Provider]
GO

ALTER TABLE [dbo].[Payment] ADD  DEFAULT ('NZD') FOR [Currency]
GO

ALTER TABLE [dbo].[Payment] ADD  CONSTRAINT [DF_Payment_CreatedAt]  DEFAULT (sysutcdatetime()) FOR [CreatedAt]
GO

ALTER TABLE [dbo].[Payment]  WITH CHECK ADD  CONSTRAINT [FK_Payment_AspNetUsers_UserId] FOREIGN KEY([UserId])
REFERENCES [dbo].[AspNetUsers] ([Id])
GO

ALTER TABLE [dbo].[Payment] CHECK CONSTRAINT [FK_Payment_AspNetUsers_UserId]
GO

ALTER TABLE [dbo].[Payment]  WITH CHECK ADD  CONSTRAINT [FK_Payment_Bill_BillId] FOREIGN KEY([BillId])
REFERENCES [dbo].[Bill] ([BillId])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[Payment] CHECK CONSTRAINT [FK_Payment_Bill_BillId]
GO


