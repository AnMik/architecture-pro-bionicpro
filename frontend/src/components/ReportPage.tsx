import React, { useState, useEffect } from 'react';
import { useAuth } from '../hooks/useAuth';
import reportService from '../services/reportService';
import { PdfReportResponse } from '../types/auth';
import './ReportPage.css';

const ReportPage: React.FC = () => {
  const { state, login, logout, validateSession } = useAuth();
  console.debug(state)

  const [report, setReport] = useState<PdfReportResponse | undefined>(undefined);

  useEffect(
    () => {
      const getReports = async () => { 
        const response = await reportService.getPdf(state.userId);
        setReport(response);
      };
      getReports();
    },
    []);

  const handleLogout = async () => { await logout(); window.location.href = '/login'; };

  return (
    <div className="report-container">
      <header className="report-header">
        <h1>Отчеты</h1>
        <div className="user-info">
          <span>Пользователь: {state.userId}</span>
          <button onClick={handleLogout} className="logout-button">
            Выход
          </button>
        </div>
      </header>

      {
        (
          <div className="reports-list">
            <a href={report?.reportUrl}>{report?.reportName} ({(report?.isFromCache ?? false) == true ? "из кэша" : "сгенерирован"})</a>
          </div>
        )
      }
    </div>
  );
};

export default ReportPage;
