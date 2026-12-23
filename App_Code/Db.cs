using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

/// <summary>Small ADO.NET helper used by every page.</summary>
public static class Db
{
    public static string ConnStr
    {
        get { return ConfigurationManager.ConnectionStrings["OCPS"].ConnectionString; }
    }

    public static SqlConnection Open()
    {
        SqlConnection c = new SqlConnection(ConnStr);
        c.Open();
        return c;
    }

    /// <summary>True for "duplicate key" errors (UNIQUE constraint / unique index).</summary>
    public static bool IsDuplicate(SqlException ex)
    {
        return ex != null && (ex.Number == 2627 || ex.Number == 2601);
    }

    public static SqlParameter P(string name, object value)
    {
        return new SqlParameter(name, value == null ? DBNull.Value : value);
    }

    private static SqlCommand Cmd(SqlConnection c, string sql, SqlParameter[] p)
    {
        SqlCommand cmd = new SqlCommand(sql, c);
        if (p != null) cmd.Parameters.AddRange(p);
        return cmd;
    }

    public static DataTable Table(string sql, params SqlParameter[] p)
    {
        using (SqlConnection c = Open())
        using (SqlDataAdapter da = new SqlDataAdapter(Cmd(c, sql, p)))
        {
            DataTable t = new DataTable();
            da.Fill(t);
            return t;
        }
    }

    public static object Scalar(string sql, params SqlParameter[] p)
    {
        using (SqlConnection c = Open())
        {
            object o = Cmd(c, sql, p).ExecuteScalar();
            return o == DBNull.Value ? null : o;
        }
    }

    public static int Exec(string sql, params SqlParameter[] p)
    {
        using (SqlConnection c = Open())
        {
            return Cmd(c, sql, p).ExecuteNonQuery();
        }
    }

    public static DataTable Table(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] p)
    {
        SqlCommand cmd = Cmd(c, sql, p);
        cmd.Transaction = tx;
        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
        {
            DataTable t = new DataTable();
            da.Fill(t);
            return t;
        }
    }

    // helpers that run inside an existing transaction
    public static object Scalar(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] p)
    {
        SqlCommand cmd = Cmd(c, sql, p);
        cmd.Transaction = tx;
        object o = cmd.ExecuteScalar();
        return o == DBNull.Value ? null : o;
    }

    public static int Exec(SqlConnection c, SqlTransaction tx, string sql, params SqlParameter[] p)
    {
        SqlCommand cmd = Cmd(c, sql, p);
        cmd.Transaction = tx;
        return cmd.ExecuteNonQuery();
    }
}
