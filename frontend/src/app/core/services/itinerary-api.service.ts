import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateStayDetailDto,
  CreateTravelSegmentDto,
  ItineraryResponseDto,
  StayDetailDto,
  TravelSegmentDto,
  UpdateStayDetailDto,
  UpdateTravelSegmentDto
} from '../models/itinerary.models';

@Injectable({
  providedIn: 'root'
})
export class ItineraryApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/travel-requests`;

  getItinerary(travelRequestId: number): Observable<ItineraryResponseDto> {
    return this.http.get<ItineraryResponseDto>(`${this.baseUrl}/${travelRequestId}/itinerary`);
  }

  addSegment(travelRequestId: number, dto: CreateTravelSegmentDto): Observable<TravelSegmentDto> {
    return this.http.post<TravelSegmentDto>(`${this.baseUrl}/${travelRequestId}/segments`, dto);
  }

  updateSegment(travelRequestId: number, segmentId: number, dto: UpdateTravelSegmentDto): Observable<TravelSegmentDto> {
    return this.http.put<TravelSegmentDto>(`${this.baseUrl}/${travelRequestId}/segments/${segmentId}`, dto);
  }

  deleteSegment(travelRequestId: number, segmentId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${travelRequestId}/segments/${segmentId}`);
  }

  addStay(travelRequestId: number, dto: CreateStayDetailDto): Observable<StayDetailDto> {
    return this.http.post<StayDetailDto>(`${this.baseUrl}/${travelRequestId}/stays`, dto);
  }

  updateStay(travelRequestId: number, stayId: number, dto: UpdateStayDetailDto): Observable<StayDetailDto> {
    return this.http.put<StayDetailDto>(`${this.baseUrl}/${travelRequestId}/stays/${stayId}`, dto);
  }

  deleteStay(travelRequestId: number, stayId: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${travelRequestId}/stays/${stayId}`);
  }
}

