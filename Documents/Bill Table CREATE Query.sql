USE [FS25_Group3_Project]
GO

SET ANSI_NULLS ON
GO

SET QUOTED_IDENTIFIER ON
GO

CREATE TABLE [dbo].[Bill](
	[BillId] [int] IDENTITY(1,1) NOT NULL,
	[BillerId] [int] NOT NULL,
	[AmountDue] [decimal](18, 2) NOT NULL,
	[DueDate] [date] NOT NULL,
	[BillStatus] [varchar](10) NOT NULL,
	[AccountNumber] [nvarchar](50) NULL,
 CONSTRAINT [PK_Bill] PRIMARY KEY CLUSTERED 
(
	[BillId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [dbo].[Bill]  WITH CHECK ADD  CONSTRAINT [FK_Bill_Biller_BillerId] FOREIGN KEY([BillerId])
REFERENCES [dbo].[Biller] ([BillerId])
ON DELETE CASCADE
GO

ALTER TABLE [dbo].[Bill] CHECK CONSTRAINT [FK_Bill_Biller_BillerId]
GO

ALTER TABLE [dbo].[Bill]  WITH CHECK ADD  CONSTRAINT [CK_Bill_BillStatus] CHECK  (([BillStatus]='Overdue' OR [BillStatus]='Paid' OR [BillStatus]='Pending'))
GO

ALTER TABLE [dbo].[Bill] CHECK CONSTRAINT [CK_Bill_BillStatus]
GO


