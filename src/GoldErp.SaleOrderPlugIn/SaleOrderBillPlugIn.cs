using Kingdee.BOS.App.Data;
using Kingdee.BOS.Core.Bill.PlugIn;
using Kingdee.BOS.Core.DynamicForm.PlugIn.Args;
using Kingdee.BOS.Orm.DataEntity;
using System;
using System.Dynamic;

namespace GoldErp.SaleOrderPlugIn
{
    /// <summary>
    /// 金蝶云星空销售订单自定义插件
    /// 功能：1. 保存前金额/信用额度校验 2. 自动填写备注 3. 审核后更新客户累计消费
    /// 开发人：你的名字
    /// 开发日期：2025-05
    /// </summary>
    public class SaleOrderBillPlugIn : AbstractBillPlugIn
    {
        public override void BeforeSave(BeforeSaveEventArgs e)
        {
            base.BeforeSave(e);
            try
            {
                DynamicObject billModel = this.Model.DataObject;
                decimal totalAmount = Convert.ToDecimal(billModel["TotalAmount"]);
                string customerName = Convert.ToString(billModel["CustomerName"]);
                decimal remainCredit = Convert.ToDecimal(billModel["RemainCredit"]);
                DateTime createDate = Convert.ToDateTime(billModel["CreateDate"]);

                // 校验1：订单金额不能小于等于0
                if (totalAmount <= 0)
                {
                    e.Cancel = true;
                    this.View.ShowErrMessage("订单总金额不能小于等于0，请检查订单明细！");
                    return;
                }

                // 校验2：订单金额不能超过客户剩余信用额度
                if (totalAmount > remainCredit)
                {
                    e.Cancel = true;
                    this.View.ShowErrMessage($"订单金额{totalAmount}元，超过客户剩余信用额度{remainCredit}元！");
                    return;
                }

                // 自动填写备注
                billModel["Remark"] = $"{customerName}的订单，创建于{createDate:yyyy-MM-dd HH:mm:ss}";
                this.View.ShowMessage("订单校验通过，已自动填写备注！");
            }
            catch (Exception ex)
            {
                e.Cancel = true;
                this.View.ShowErrMessage($"保存前处理失败：{ex.Message}");
            }
        }

        public override void AfterAudit(AfterAuditEventArgs e)
        {
            base.AfterAudit(e);
            try
            {
                DynamicObject billModel = this.Model.DataObject;
                string billNo = Convert.ToString(billModel["BillNo"]);
                int customerId = Convert.ToInt32(billModel["CustomerID"]);
                decimal totalAmount = Convert.ToDecimal(billModel["TotalAmount"]);

                // 金蝶专用DBUtils更新客户累计消费
                string updateSql = @"
                    UPDATE t_Customer 
                    SET TotalConsume = ISNULL(TotalConsume, 0) + @TotalAmount
                    WHERE FID = @CustomerID;";

                int affectedRows = DBUtils.Execute(this.Context, updateSql,
                    new SqlParam("@TotalAmount", totalAmount),
                    new SqlParam("@CustomerID", customerId));

                if (affectedRows > 0)
                    this.View.ShowMessage($"订单{billNo}审核成功，已更新客户累计消费！");
            }
            catch (Exception ex)
            {
                this.View.ShowErrMessage($"审核后处理失败：{ex.Message}");
            }
        }
    }
}