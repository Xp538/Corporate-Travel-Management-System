import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateExpenseDto,
  ExpenseDecisionDto,
  ExpenseDto,
  ReceiptFileDto,
  ReimbursementStatusDto
} from '../models/expense.models';

@Injectable({
  providedIn: 'root'
})
export class ExpensesApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api`;

  getExpensesForRequest(requestId: number): Observable<ExpenseDto[]> {
    return this.http.get<ExpenseDto[]>(`${this.baseUrl}/travel-requests/${requestId}/expenses`);
  }

  createExpense(requestId: number, dto: CreateExpenseDto): Observable<ExpenseDto> {
    return this.http.post<ExpenseDto>(`${this.baseUrl}/travel-requests/${requestId}/expenses`, dto);
  }

  getExpenseById(expenseId: number): Observable<ExpenseDto> {
    return this.http.get<ExpenseDto>(`${this.baseUrl}/expenses/${expenseId}`);
  }

  financeDecision(expenseId: number, dto: ExpenseDecisionDto): Observable<ExpenseDto> {
    return this.http.post<ExpenseDto>(`${this.baseUrl}/expenses/${expenseId}/finance-decision`, dto);
  }

  updateReimbursementStatus(expenseId: number, dto: ReimbursementStatusDto): Observable<ExpenseDto> {
    return this.http.put<ExpenseDto>(`${this.baseUrl}/expenses/${expenseId}/reimbursement-status`, dto);
  }

  uploadReceipt(expenseId: number, file: File): Observable<ReceiptFileDto> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    return this.http.post<ReceiptFileDto>(`${this.baseUrl}/expenses/${expenseId}/receipt`, formData);
  }

  downloadReceipt(expenseId: number): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/expenses/${expenseId}/receipt`, {
      responseType: 'blob'
    });
  }

  deleteReceipt(expenseId: number): Observable<ExpenseDto> {
    return this.http.delete<ExpenseDto>(`${this.baseUrl}/expenses/${expenseId}/receipt`);
  }
}

