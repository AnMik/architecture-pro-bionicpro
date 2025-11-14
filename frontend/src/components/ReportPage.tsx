import React, { useState, useEffect } from 'react';
import { useAuth } from '../hooks/useAuth';
import reportService from '../services/reportService';
import { ReportResponse } from '../types/auth';
import './ReportPage.css';

const ReportPage: React.FC = () => {
  const { state, login, logout, validateSession } = useAuth();
  console.debug('ReportPage')
  console.debug(state)

  const [reports, setReports] = useState<ReportResponse[]>([]);

  useEffect(
    () => {
      const getReports = async () => { 
        const response = await reportService.get(state.userId);
        setReports(response);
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
        reports && reports.length > 0 ? (
          <div className="reports-list">
            {reports.map((report) => (
              <div key={report.createdAt} className="report-card">
                <h2>{report.name}</h2>
                <p>Телефон: {report.phone}</p>
                <p>E-mail: {report.email}</p>
                <p>Тип протеза: {report.prosthesisType}</p>
                <p>Группа мышц: {report.muscleGroup}</p>
                <p>Частота сигнала: {report.signalFrequency}</p>
                <p>Длительность сигнала: {report.signalDuration}</p>
                <p>Амплитуда сигнала: {report.signalAmplitude}</p>
                <p>Время сигнала: {report.signalTime}</p>
                <p>Создано: {report.createdAt}</p>
              </div>
            ))}
          </div>
        ) : (<div>Отчёты не найдены</div>)
      }
    </div>
  );
};

export default ReportPage;
