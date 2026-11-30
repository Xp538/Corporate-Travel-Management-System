// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For itinerary 

export interface TravelSegmentDto {
  id: number;
  travelRequestId: number;
  mode?: string | null;
  origin?: string | null;
  destination?: string | null;
  departureAt: string;
  arrivalAt: string;
  notes?: string | null;
}

export interface CreateTravelSegmentDto {
  mode: string;
  origin: string;
  destination: string;
  departureAt: string;
  arrivalAt: string;
  notes?: string | null;
}

export interface UpdateTravelSegmentDto {
  mode: string;
  origin: string;
  destination: string;
  departureAt: string;
  arrivalAt: string;
  notes?: string | null;
}

export interface StayDetailDto {
  id: number;
  travelRequestId: number;
  accommodationName?: string | null;
  address?: string | null;
  checkInDate: string;
  checkOutDate: string;
  notes?: string | null;
}

export interface CreateStayDetailDto {
  accommodationName: string;
  address?: string | null;
  checkInDate: string;
  checkOutDate: string;
  notes?: string | null;
}

export interface UpdateStayDetailDto {
  accommodationName: string;
  address?: string | null;
  checkInDate: string;
  checkOutDate: string;
  notes?: string | null;
}

export interface ItineraryResponseDto {
  travelRequestId: number;
  segments?: TravelSegmentDto[] | null;
  stays?: StayDetailDto[] | null;
}

